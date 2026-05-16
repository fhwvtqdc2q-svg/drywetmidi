using Melanchall.DryWetMidi.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Melanchall.DryWetMidi.Multimedia
{
    /// <summary>
    /// Provides a way to watch devices adding/removing in the system. More info in the
    /// <see href="xref:a_dev_watcher">Devices watcher</see> article.
    /// </summary>
    public sealed class DevicesWatcher
    {
        #region Events

        /// <summary>
        /// Occurs when a MIDI device has been added to the system.
        /// </summary>
        public event EventHandler<DeviceAddedRemovedEventArgs> DeviceAdded;

        /// <summary>
        /// Occurs when a MIDI device has been removed from the system.
        /// </summary>
        public event EventHandler<DeviceAddedRemovedEventArgs> DeviceRemoved;

        #endregion

        #region Fields

        private static volatile DevicesWatcher _instance;
        private static readonly object _lockObject = new object();

        private Thread _thread;
        private bool _isThreadRunning;

        private HashSet<InputDevice> _inputDevices;
        private HashSet<OutputDevice> _outputDevices;

        #endregion

        #region Constructor

        private DevicesWatcher()
        {
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the instance of <see cref="DevicesWatcher"/>.
        /// </summary>
        /// <exception cref="PlatformNotSupportedException">Devices watcher API is not supported on the current operating system.</exception>
        public static DevicesWatcher Instance
        {
            get
            {
                // TODO: better exception type
                if (LibraryConfiguration.GetDevicesWatcherApiType() == DevicesWatcherApiType.None)
                    throw new PlatformNotSupportedException("Devices watcher API is not supported on the current operating system.");

                if (_instance == null)
                {
                    lock (_lockObject)
                    {
                        if (_instance == null)
                        {
                            // Register cleanup handlers FIRST so they fire before
                            // MidiDevicesSession's ProcessExit handler. This guarantees the
                            // polling thread is joined (and stopped) before the native session
                            // is disposed, preventing a race where the still-running thread
                            // calls GetSessionHandle() on an already-disposed handle and
                            // inadvertently reopens a native session whose callbacks are never
                            // cleaned up and may fire during CLR teardown.
                            AppDomain.CurrentDomain.DomainUnload += OnDomainUnloadOrExit;
                            AppDomain.CurrentDomain.ProcessExit += OnDomainUnloadOrExit;

                            try
                            {
                                var sessionHandle = MidiDevicesSession.GetSessionHandle();
                                _instance = new DevicesWatcher();

                                var subscribeToSessionEvents = true;

                                if (CommonApi.Api_GetApiType() == CommonApi.API_TYPE.API_TYPE_WIN &&
                                    (LibraryConfiguration.GetDevicesWatcherApiType() == DevicesWatcherApiType.DevicesPolling || !LibraryConfiguration.UseWindowsMidiServices))
                                {
                                    subscribeToSessionEvents = false;
                                    _instance.StartPolling();
                                }

                                if (subscribeToSessionEvents)
                                {
                                    MidiDevicesSession.InputDeviceAdded += _instance.OnInputDeviceAdded;
                                    MidiDevicesSession.InputDeviceRemoved += _instance.OnInputDeviceRemoved;
                                    MidiDevicesSession.OutputDeviceAdded += _instance.OnOutputDeviceAdded;
                                    MidiDevicesSession.OutputDeviceRemoved += _instance.OnOutputDeviceRemoved;
                                }
                            }
                            catch (Exception ex)
                            {
                                LibraryConfiguration.OnLibraryActivityMessageReceived(null, $"Devices watcher initialization thrown an exception:{Environment.NewLine}{ex}");
                                throw;
                            }
                        }
                    }
                }

                return _instance;
            }
        }

        #endregion

        #region Methods

        private static void OnDomainUnloadOrExit(object sender, EventArgs e)
        {
            if (_instance == null)
                return;

            Thread threadToJoin = null;

            lock (_lockObject)
            {
                if (_instance != null)
                {
                    _instance._isThreadRunning = false;

                    if (_instance._thread != null)
                    {
                        _instance._thread.Interrupt();
                        threadToJoin = _instance._thread;
                    }

                    if (_instance._thread == null)
                    {
                        MidiDevicesSession.InputDeviceAdded -= _instance.OnInputDeviceAdded;
                        MidiDevicesSession.InputDeviceRemoved -= _instance.OnInputDeviceRemoved;
                        MidiDevicesSession.OutputDeviceAdded -= _instance.OnOutputDeviceAdded;
                        MidiDevicesSession.OutputDeviceRemoved -= _instance.OnOutputDeviceRemoved;
                    }
                }
            }

            threadToJoin?.Join();

            lock (_lockObject)
            {
                if (_instance?._thread != null)
                {
                    foreach (var inputDevice in _instance._inputDevices)
                    {
                        inputDevice.Dispose();
                    }

                    foreach (var outputDevice in _instance._outputDevices)
                    {
                        outputDevice.Dispose();
                    }
                }
            }
        }

        private void StartPolling()
        {
            _inputDevices = new HashSet<InputDevice>(DevicesManager.Instance.GetAllInputDevices());
            _outputDevices = new HashSet<OutputDevice>(DevicesManager.Instance.GetAllOutputDevices());

            _thread = new Thread(() =>
            {
                while (_isThreadRunning)
                {
                    try
                    {
                        var devicesToDispose = new HashSet<MidiDevice>();

                        var actualInputDevices = DevicesManager.Instance.GetAllInputDevices();
                        var currentOutputDevices = DevicesManager.Instance.GetAllOutputDevices();

                        foreach (var inputDevice in actualInputDevices)
                        {
                            if (_inputDevices.Add(inputDevice))
                                DeviceAdded?.Invoke(this, new DeviceAddedRemovedEventArgs(DevicesManager.CloneInputDevice(inputDevice, MidiDevice.CreationContext.AddedDevice)));
                            else
                                devicesToDispose.Add(inputDevice);
                        }

                        foreach (var inputDevice in _inputDevices.ToArray())
                        {
                            if (!actualInputDevices.Contains(inputDevice))
                            {
                                _inputDevices.Remove(inputDevice);
                                DeviceRemoved?.Invoke(this, new DeviceAddedRemovedEventArgs(DevicesManager.CloneInputDevice(inputDevice, MidiDevice.CreationContext.RemovedDevice)));
                                devicesToDispose.Add(inputDevice);
                            }
                        }

                        foreach (var outputDevice in currentOutputDevices)
                        {
                            if (_outputDevices.Add(outputDevice))
                                DeviceAdded?.Invoke(this, new DeviceAddedRemovedEventArgs(DevicesManager.CloneOutputDevice(outputDevice, MidiDevice.CreationContext.AddedDevice)));
                            else
                                devicesToDispose.Add(outputDevice);
                        }

                        foreach (var outputDevice in _outputDevices.ToArray())
                        {
                            if (!currentOutputDevices.Contains(outputDevice))
                            {
                                _outputDevices.Remove(outputDevice);
                                DeviceRemoved?.Invoke(this, new DeviceAddedRemovedEventArgs(DevicesManager.CloneOutputDevice(outputDevice, MidiDevice.CreationContext.RemovedDevice)));
                                devicesToDispose.Add(outputDevice);
                            }
                        }

                        foreach (var device in devicesToDispose)
                        {
                            device.Dispose();
                        }
                    }
                    catch (ThreadInterruptedException)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        LibraryConfiguration.OnLibraryActivityMessageReceived(this, $"Devices watcher polling loop iteration thrown an exception:{Environment.NewLine}{ex}");
                    }

                    try
                    {
                        Thread.Sleep(1000);
                    }
                    catch (ThreadInterruptedException)
                    {
                        return;
                    }
                }
            });

            _thread.IsBackground = true;
            _isThreadRunning = true;
            _thread.Start();
        }

        private void OnInputDeviceAdded(object sender, IntPtr info)
        {
            DeviceAdded?.Invoke(this, new DeviceAddedRemovedEventArgs(new InputDevice(info, MidiDevice.CreationContext.AddedDevice)));
        }

        private void OnInputDeviceRemoved(object sender, IntPtr info)
        {
            DeviceRemoved?.Invoke(this, new DeviceAddedRemovedEventArgs(new InputDevice(info, MidiDevice.CreationContext.RemovedDevice)));
        }

        private void OnOutputDeviceAdded(object sender, IntPtr info)
        {
            DeviceAdded?.Invoke(this, new DeviceAddedRemovedEventArgs(new OutputDevice(info, MidiDevice.CreationContext.AddedDevice)));
        }

        private void OnOutputDeviceRemoved(object sender, IntPtr info)
        {
            DeviceRemoved?.Invoke(this, new DeviceAddedRemovedEventArgs(new OutputDevice(info, MidiDevice.CreationContext.RemovedDevice)));
        }

        #endregion
    }
}
