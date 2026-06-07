param (
  [Parameter(Mandatory)]
  [string]$portsNames,
  [Parameter(Mandatory)]
  [string]$arch)

$location = Get-Location
Write-Host "Current location: $location"
Write-Host "Requested architecture: $arch"

Write-Host "Checking Audio/MIDI service status..."
$serviceName = "Audiosrv"
$service = Get-Service -Name "$serviceName"

if ($service.Status -ne 'Running')
{
  Write-Host "Audio/MIDI service is not started; starting..."
  Start-Service "$serviceName"
}

Write-Host "Audio/MIDI service is started"

$ports = $portsNames.Split(',')

if ($arch -eq 'arm64')
{
  # The teVirtualMIDI SDK from Tobias Erichsen ships an x86/x64 kernel driver
  # only - it has no ARM64 build - so it cannot be used on windows-11-arm.
  # Instead we use the loopback endpoints built into Windows MIDI Services
  # (WMS), delivered by KB5074105 and pre-enabled on the windows-11-arm image
  # (see actions/runner-images#13779). No third-party driver is required.

  Write-Host "Verifying Windows MIDI Services is enabled..."
  $drivers32 = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Drivers32"
  $midi1 = (Get-ItemProperty -Path $drivers32 -Name "midi1" -ErrorAction SilentlyContinue).midi1
  if ($midi1 -ne "wdmaud2.drv")
  {
    throw "Windows MIDI Services is not enabled: Drivers32\midi1 = '$midi1' (expected 'wdmaud2.drv'). The runner image must include KB5074105 with WMS enabled."
  }
  Write-Host "WMS registry entry verified (Drivers32\midi1 = wdmaud2.drv)."

  Write-Host "Installing Windows MIDI Services Runtime and Tools (provides the 'midi' console)..."
  winget install --id Microsoft.MIDI.SDK --exact --silent --accept-source-agreements --accept-package-agreements --disable-interactivity
  if ($LASTEXITCODE -ne 0)
  {
    throw "Failed to install Microsoft.MIDI.SDK via winget (exit code $LASTEXITCODE)."
  }
  Write-Host "Installed."

  # The SDK installs midi.exe under Program Files; make sure it is resolvable
  # in this session even if the installer did not refresh PATH.
  if (-not (Get-Command "midi" -ErrorAction SilentlyContinue))
  {
    $midiExe = Get-ChildItem -Path "$env:ProgramFiles\Windows MIDI Services" -Recurse -Filter "midi.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $midiExe)
    {
      throw "midi.exe was not found after installing Microsoft.MIDI.SDK."
    }
    $env:PATH = "$($midiExe.DirectoryName);$env:PATH"
  }
  Write-Host "midi console resolved: $((Get-Command midi).Source)"

  # WMS loopback endpoints are bidirectional A<->B pairs and are transient
  # (they exist until the MIDI service restarts), which suits a CI run.
  ForEach ($port in $ports)
  {
    Write-Host "Creating WMS loopback endpoint pair for '$port'..."
    midi loopback create --name-a "$port" --name-b "$port B"
    if ($LASTEXITCODE -ne 0)
    {
      throw "Failed to create WMS loopback endpoint '$port' (exit code $LASTEXITCODE)."
    }
    Write-Host "$port is up."
  }

  Write-Host "WMS loopback endpoints created."
  return
}

# x86/x64: use the teVirtualMIDI SDK (original behavior).

Write-Host "Downloading virtualMIDI SDK..."
$ProgressPreference = 'SilentlyContinue'
Invoke-WebRequest -Uri "http://www.tobias-erichsen.de/wp-content/uploads/2020/01/teVirtualMIDISDKSetup_1_3_0_43.zip" -OutFile "$location\teVirtualMIDISDKSetup.zip"
Write-Host "Downloaded."

Write-Host "Extracting virtualMIDI SDK installer..."
Expand-Archive -LiteralPath "$location\teVirtualMIDISDKSetup.zip" -DestinationPath "$location\VirtualMIDISDKSetup"
Write-Host "Extracted."

$installer = Get-ChildItem -Path "$location\VirtualMIDISDKSetup" -File -Filter "*.exe"

Write-Host "Installing virtualMIDI SDK..."
Start-Process -FilePath $installer.FullName -NoNewWindow -Wait -ArgumentList "/quiet"
Write-Host "Installed."

Write-Host "Building CreateLoopbackPort..."
dotnet publish "$location/Resources/Utilities/CreateLoopbackPort_Windows/CreateLoopbackPort.sln" -c Release -r "win-$arch" -o "$location/CreateLoopbackPort"
Write-Host "Built."

Write-Host "Ports names string: $portsNames"

ForEach ($port in $ports)
{
  Write-Host "Running $port port..."
  Start-Process "$location/CreateLoopbackPort/CreateLoopbackPort.exe" -ArgumentList """$port"""
  Write-Host "$port is up."
}
