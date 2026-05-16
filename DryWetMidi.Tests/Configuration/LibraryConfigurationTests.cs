using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Tests.Attributes;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;

namespace Melanchall.DryWetMidi.Tests.Configuration
{
    [TestFixture]
    public sealed class LibraryConfigurationTests
    {
        #region Test methods

        [Test]
        public void GetConfigurationSummary()
        {
            var summary = LibraryConfiguration.GetConfigurationSummary();
            ClassicAssert.IsNotNull(summary, "Summary is null.");
            ClassicAssert.IsNotEmpty(summary, "Summary is empty.");
        }

#if !NATIVELESS
        [NativeApiRequired]
        [AdvancedApiRequired]
        [WinOnly]
        [Test]
        public void CheckCapabilitiesWithWindowsMidiServicesUsage([Values] bool useWms)
        {
            MidiConfiguration.ResetHandle();

            try
            {
                LibraryConfiguration.UseWindowsMidiServices = useWms;

                ClassicAssert.AreEqual(useWms, LibraryConfiguration.IsDevicesMultiClientAccessAvailable(), "Invalid devices multi-client access availability.");
                ClassicAssert.AreEqual(useWms ? DevicesWatcherApiType.Native : DevicesWatcherApiType.DevicesPolling, LibraryConfiguration.GetDevicesWatcherApiType(), "Invalid devices watcher API type.");
                ClassicAssert.AreEqual(useWms, LibraryConfiguration.IsParentDeviceApiAvailable(), "Invalid parent device API availability.");
                ClassicAssert.AreEqual(useWms, LibraryConfiguration.IsVirtualDeviceApiAvailable(), "Invalid virtual device API availability.");
            }
            finally
            {
                MidiConfiguration.ResetHandle();
                LibraryConfiguration.UseWindowsMidiServices = true;
            }
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [Test]
        public void IsDevicesMultiClientAccessAvailable()
        {
            ClassicAssert.IsTrue(LibraryConfiguration.IsDevicesMultiClientAccessAvailable(), "Invalid devices multi-client access availability.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [Test]
        public void IsDevicesWatcherApiAvailable_Native()
        {
            ClassicAssert.AreEqual(DevicesWatcherApiType.Native, LibraryConfiguration.GetDevicesWatcherApiType(), "Invalid devices watcher API type.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired(false)]
        [WinOnly]
        [Test]
        public void IsDevicesWatcherApiAvailable_DevicesPolling()
        {
            ClassicAssert.AreEqual(DevicesWatcherApiType.DevicesPolling, LibraryConfiguration.GetDevicesWatcherApiType(), "Invalid devices watcher API type.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [WinOnly]
        [Test]
        public void IsDevicesWatcherApiAvailable_DevicesPolling_NonWms()
        {
            MidiConfiguration.ResetHandle();

            try
            {
                LibraryConfiguration.UseWindowsMidiServices = false;
                ClassicAssert.AreEqual(DevicesWatcherApiType.DevicesPolling, LibraryConfiguration.GetDevicesWatcherApiType(), "Invalid devices watcher API type.");

            }
            finally
            {
                MidiConfiguration.ResetHandle();
                LibraryConfiguration.UseWindowsMidiServices = true;
            }
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [Test]
        public void IsParentDeviceApiAvailable()
        {
            ClassicAssert.IsTrue(LibraryConfiguration.IsParentDeviceApiAvailable(), "Invalid parent device API availability.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [Test]
        public void IsVirtualDeviceApiAvailable()
        {
            ClassicAssert.IsTrue(LibraryConfiguration.IsVirtualDeviceApiAvailable(), "Invalid virtual device API availability.");
        }

        [NativeApiRequired]
        [Test]
        public void NativeApiMessageReceived()
        {
            var message = string.Empty;

            LibraryConfiguration.LibraryActivityMessageReceived += (_, args) => message = args.Message;

            var configurationHandle = MidiConfiguration.GetConfigurationHandle();
            MidiConfigurationApi.Api_CheckNativeApiActivityCallback(configurationHandle);

            ClassicAssert.IsNotNull(message, "Message is null.");
            ClassicAssert.IsNotEmpty(message, "Message is empty.");

            Console.WriteLine(message);
        }

        [NativeApiRequired]
        [WinOnly]
        [Test]
        public void NativeApiMessageReceivedOnWinRtError()
        {
            var message = string.Empty;

            LibraryConfiguration.LibraryActivityMessageReceived += (_, args) => message = args.Message;

            var configurationHandle = MidiConfiguration.GetConfigurationHandle();
            MidiConfigurationApi.Api_CheckWinRtErrorHandling_Win(configurationHandle);

            ClassicAssert.IsNotNull(message, "Message is null.");
            ClassicAssert.IsNotEmpty(message, "Message is empty.");

            Console.WriteLine(message);
        }

        [NativeApiRequired]
        [WinOnly]
        [Test]
        public void NativeApiMessageReceivedOnStdException()
        {
            var message = string.Empty;

            LibraryConfiguration.LibraryActivityMessageReceived += (_, args) => message = args.Message;

            var configurationHandle = MidiConfiguration.GetConfigurationHandle();
            MidiConfigurationApi.Api_CheckStdExceptionHandling_Win(configurationHandle);

            ClassicAssert.IsNotNull(message, "Message is null.");
            ClassicAssert.IsNotEmpty(message, "Message is empty.");

            Console.WriteLine(message);
        }
#endif

        #endregion
    }
}
