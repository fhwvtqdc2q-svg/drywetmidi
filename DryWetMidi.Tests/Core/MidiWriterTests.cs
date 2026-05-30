using System;
using System.IO;
using Melanchall.DryWetMidi.Core;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace Melanchall.DryWetMidi.Tests.Core
{
    [TestFixture]
    public sealed class MidiWriterTests
    {
        #region Test methods

        [Test]
        public void WriteBytes_Span_WithoutBuffering()
        {
            using (var stream = new MemoryStream())
            using (var writer = new MidiWriter(stream, new WriterSettings { UseBuffering = false }))
            {
                var data = stackalloc byte[] { 0x01, 0x22, 0x33, 0x44 };

                writer.WriteBytes(new ReadOnlySpan<byte>(data, 1, 2));

                CollectionAssert.AreEqual(new byte[] { 0x22, 0x33 }, stream.ToArray());
                Assert.That(writer.Length, Is.EqualTo(2));
            }
        }

        [Test]
        public void WriteBytes_Span_WithBuffering()
        {
            using (var stream = new MemoryStream())
            {
                var writer = new MidiWriter(stream, new WriterSettings { UseBuffering = true, BufferSize = 2 });
                var data = stackalloc byte[] { 0x41, 0x52, 0x63, 0x74, 0x85 };

                writer.WriteBytes(data);
                Assert.That(writer.Length, Is.EqualTo(5));
                writer.Dispose();

                CollectionAssert.AreEqual(new byte[] { 0x41, 0x52, 0x63, 0x74, 0x85 }, stream.ToArray());
            }
        }

        #endregion
    }
}
