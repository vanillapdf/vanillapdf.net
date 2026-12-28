using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfUtils
{
    [TestFixture]
    public class PdfBufferTest
    {
        [TestCase("", "")]
        [TestCase("f", "Zg==")]
        [TestCase("foobar", "Zm9vYmFy")]
        public void TestBase64RoundTrip(string text, string base64)
        {
            using var buffer = PdfBuffer.CreateFromData(System.Text.Encoding.ASCII.GetBytes(text));
            using var encoded = buffer.ToBase64();
            ClassicAssert.AreEqual(base64, encoded.StringData);

            using var decoded = PdfBuffer.CreateFromBase64(encoded);
            ClassicAssert.AreEqual(text, decoded.StringData);
        }

        [Test]
        public void TestBase64BinaryDataWithLineBreaks()
        {
            var data = new byte[256];
            for (int i = 0; i < data.Length; ++i) {
                data[i] = (byte)i;
            }

            using var buffer = PdfBuffer.CreateFromData(data);
            using var encoded = buffer.ToBase64();
            ClassicAssert.AreEqual(Convert.ToBase64String(data), encoded.StringData);

            // Line breaks are never written, but they are skipped when decoding
            using var wrapped = PdfBuffer.Create();
            wrapped.StringData = Convert.ToBase64String(data, Base64FormattingOptions.InsertLineBreaks);
            using var decoded = PdfBuffer.CreateFromBase64(wrapped);
            CollectionAssert.AreEqual(data, decoded.ToArray());
        }

        [TestCase("Zg=")]
        [TestCase("Zm9v!mFy")]
        public void TestBase64RejectsInvalidText(string base64)
        {
            using var buffer = PdfBuffer.CreateFromData(System.Text.Encoding.ASCII.GetBytes(base64));
            Assert.Throws<PdfParameterValueException>(() => PdfBuffer.CreateFromBase64(buffer));
        }

        [Test]
        public void TestData()
        {
            using var Buffer = PdfBuffer.Create();
            var testData = new byte[1024];

            Buffer.Data = testData;

            ClassicAssert.IsTrue(testData.SequenceEqual(Buffer.Data));
        }

        [Test]
        public void TestDataEmpty()
        {
            using var Buffer = PdfBuffer.Create();
            var testData = new byte[0];

            Buffer.Data = testData;

            ClassicAssert.IsTrue(testData.SequenceEqual(Buffer.Data));
        }

        [Test]
        public void TestCreateFromDataEmpty()
        {
            using var buffer = PdfBuffer.CreateFromData(new byte[0]);

            ClassicAssert.AreEqual(0, buffer.Data.Length);
        }

        [Test]
        public void TestCreateFromEmptySpan()
        {
            using var buffer = PdfBuffer.CreateFromData(ReadOnlySpan<byte>.Empty);

            ClassicAssert.AreEqual(0, buffer.Data.Length);
        }

        [Test]
        public void TestDataString()
        {
            const string TEST_DATA = "TEST_DATA";

            using var Buffer = PdfBuffer.Create();
            Buffer.StringData = TEST_DATA;

            ClassicAssert.AreEqual(TEST_DATA, Buffer.StringData);
        }

        [Test]
        public void TestEquality()
        {
            const string TEST_DATA = "TEST_DATA";

            using var buffer1 = PdfBuffer.Create();
            using var buffer2 = PdfBuffer.Create();

            buffer1.StringData = TEST_DATA;
            buffer2.StringData = TEST_DATA;

            ClassicAssert.IsTrue(buffer1.Equals(buffer2));
            ClassicAssert.IsTrue(buffer2.Equals(buffer1));

            ClassicAssert.AreEqual(buffer1.GetHashCode(), buffer2.GetHashCode());
        }

        [Test]
        public void TestInequality()
        {
            const string TEST_DATA1 = "TEST_DATA1";
            const string TEST_DATA2 = "TEST_DATA2";

            using var buffer1 = PdfBuffer.Create();
            using var buffer2 = PdfBuffer.Create();

            buffer1.StringData = TEST_DATA1;
            buffer2.StringData = TEST_DATA2;

            ClassicAssert.IsFalse(buffer1.Equals(buffer2));
            ClassicAssert.IsFalse(buffer2.Equals(buffer1));

            ClassicAssert.AreNotEqual(buffer1.GetHashCode(), buffer2.GetHashCode());
        }

        [Test]
        public void TestOffsetAccess()
        {
            using var buffer = PdfBuffer.Create();
            buffer.Data = new byte[2];
            buffer[0] = 0x01;
            buffer[1] = 0x02;

            ClassicAssert.AreEqual(0x01, buffer[0]);
            ClassicAssert.AreEqual(0x02, buffer[1]);
        }

        [Test]
        public void TestLength()
        {
            using var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01, 0x02, 0x03 });
            ClassicAssert.AreEqual(3, buffer.Length);

            buffer.Data = new byte[1024];
            ClassicAssert.AreEqual(1024, buffer.Length);

            buffer.Data = new byte[0];
            ClassicAssert.AreEqual(0, buffer.Length);
        }

        [Test]
        public void TestLengthAfterDispose()
        {
            var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01 });
            buffer.Dispose();

            Assert.Throws<ObjectDisposedException>(() => _ = buffer.Length);
        }

        [Test]
        public void TestCopyTo()
        {
            var expected = new byte[] { 0x01, 0x02, 0x03 };
            using var buffer = PdfBuffer.CreateFromData(expected);

            Span<byte> destination = stackalloc byte[3];
            int copied = buffer.CopyTo(destination);

            ClassicAssert.AreEqual(3, copied);
            ClassicAssert.IsTrue(destination.SequenceEqual(expected));
        }

        [Test]
        public void TestCopyToLargerDestination()
        {
            using var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01, 0x02 });

            var destination = new byte[] { 0xFF, 0xFF, 0xFF, 0xFF };
            int copied = buffer.CopyTo(destination);

            ClassicAssert.AreEqual(2, copied);
            ClassicAssert.IsTrue(new byte[] { 0x01, 0x02, 0xFF, 0xFF }.SequenceEqual(destination));
        }

        [Test]
        public void TestCopyToEmpty()
        {
            using var buffer = PdfBuffer.Create();

            ClassicAssert.AreEqual(0, buffer.CopyTo(Span<byte>.Empty));
        }

        [Test]
        public void TestCopyToDestinationTooShort()
        {
            using var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01, 0x02, 0x03 });

            var destination = new byte[2];
            Assert.Throws<ArgumentException>(() => buffer.CopyTo(destination));
            ClassicAssert.IsTrue(new byte[2].SequenceEqual(destination));
        }

        [Test]
        public void TestCopyToAfterDispose()
        {
            var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01 });
            buffer.Dispose();

            var destination = new byte[1];
            Assert.Throws<ObjectDisposedException>(() => buffer.CopyTo(destination));
        }

        [Test]
        public void TestToArray()
        {
            var expected = new byte[] { 0x01, 0x02, 0x03 };
            using var buffer = PdfBuffer.CreateFromData(expected);

            byte[] copy = buffer.ToArray();
            ClassicAssert.IsTrue(expected.SequenceEqual(copy));

            // The array is a copy, so changing it does not change the buffer
            copy[0] = 0xFF;
            ClassicAssert.AreEqual(0x01, buffer[0]);
        }

        [Test]
        public void TestToArrayEmpty()
        {
            using var buffer = PdfBuffer.Create();

            ClassicAssert.AreEqual(0, buffer.ToArray().Length);
        }

        [Test]
        public void TestIsEmpty()
        {
            using var buffer = PdfBuffer.Create();
            ClassicAssert.IsTrue(buffer.IsEmpty);

            buffer.Data = new byte[] { 0x01 };
            ClassicAssert.IsFalse(buffer.IsEmpty);
        }

        [Test]
        public void TestTryCopyTo()
        {
            using var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01, 0x02 });

            var destination = new byte[] { 0xFF, 0xFF, 0xFF };
            bool copied = buffer.TryCopyTo(destination, out int bytesWritten);

            ClassicAssert.IsTrue(copied);
            ClassicAssert.AreEqual(2, bytesWritten);
            ClassicAssert.IsTrue(new byte[] { 0x01, 0x02, 0xFF }.SequenceEqual(destination));
        }

        [Test]
        public void TestTryCopyToDestinationTooShort()
        {
            using var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01, 0x02, 0x03 });

            var destination = new byte[2];
            bool copied = buffer.TryCopyTo(destination, out int bytesWritten);

            ClassicAssert.IsFalse(copied);
            ClassicAssert.AreEqual(0, bytesWritten);
            ClassicAssert.IsTrue(new byte[2].SequenceEqual(destination));
        }

        [Test]
        public void TestTryCopyToAfterDispose()
        {
            var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01 });
            buffer.Dispose();

            var destination = new byte[1];
            Assert.Throws<ObjectDisposedException>(() => buffer.TryCopyTo(destination, out _));
        }

        [Test]
        public void TestOffsetAccessOutOfRange()
        {
            using var buffer = PdfBuffer.CreateFromData(new byte[] { 0x01, 0x02 });

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = buffer[2]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = buffer[-1]);
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer[2] = 0x03);
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer[-1] = 0x03);

            ClassicAssert.IsTrue(new byte[] { 0x01, 0x02 }.SequenceEqual(buffer.Data));
        }

        [Test]
        public void TestOffsetAccessEmpty()
        {
            using var buffer = PdfBuffer.Create();

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = buffer[0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer[0] = 0x01);
        }

        [Test]
        public void TestStability()
        {
            for (int i = 0; i < OneTimeSetup.STABILITY_REPEAT_COUNT; ++i) {
                PdfBuffer.Create();
            }

            GC.Collect();
        }

        /// <summary>
        /// Verify that concurrent read and dispose operations are thread-safe.
        /// The lock in PdfBuffer ensures no crashes occur - either the read completes
        /// successfully with correct data, or it throws ObjectDisposedException.
        /// </summary>
        [Test]
        public void TestThreadSafetyOnConcurrentDispose()
        {
            const int iterations = 1000;
            var testData = new byte[10000];
            new Random(42).NextBytes(testData);

            int successCount = 0;
            int disposedCount = 0;

            for (int i = 0; i < iterations; i++) {
                var buffer = PdfBuffer.CreateFromData(testData);

                var readThread = new Thread(() => {
                    try {
                        var result = buffer.Data;
                        ClassicAssert.IsTrue(testData.SequenceEqual(result));
                        Interlocked.Increment(ref successCount);
                    }
                    catch (ObjectDisposedException) {
                        // Safe outcome - dispose won the race
                        Interlocked.Increment(ref disposedCount);
                    }
                });

                readThread.Start();
                buffer.Dispose();
                readThread.Join();
            }

            // Both outcomes should occur in a concurrent test
            ClassicAssert.Greater(successCount + disposedCount, 0, "No operations completed");
        }

        /// <summary>
        /// Verify that accessing a disposed buffer throws ObjectDisposedException.
        /// </summary>
        [Test]
        public void TestAccessAfterDisposeThrows()
        {
            var buffer = PdfBuffer.Create();
            buffer.StringData = "test";
            buffer.Dispose();

            Assert.Throws<ObjectDisposedException>(() => { var _ = buffer.Data; });
            Assert.Throws<ObjectDisposedException>(() => { var _ = buffer.StringData; });
        }

        // Each payload has all bytes equal to its value, and a length derived from the value,
        // so every write changes the size and the native buffer reallocates.
        private const int PayloadLengthFactor = 37;
        private const int PayloadMaxValue = 200;
        private const int ConcurrentIterations = 2000;

        /// <summary>
        /// Verify that reads running concurrently with writes on the same buffer always see one
        /// complete payload. The buffer reads native memory after the native call has returned,
        /// so without the lock a read could copy memory that a concurrent write just reallocated.
        /// </summary>
        [Test]
        public void TestThreadSafetyOnConcurrentReadsAndWrites()
        {
            const int writerCount = 2;
            const int readerCount = 4;

            using var buffer = PdfBuffer.CreateFromData(CreatePayload(1));
            using var barrier = new Barrier(writerCount + readerCount);
            var failures = new ConcurrentQueue<string>();

            var threads = new List<Thread>();
            for (int i = 0; i < writerCount; ++i) {
                threads.Add(new Thread(() => RunPayloadWriter(buffer, barrier, failures)));
            }

            for (int i = 0; i < readerCount; ++i) {
                threads.Add(new Thread(() => RunPayloadReader(buffer, barrier, failures)));
            }

            threads.ForEach(thread => thread.Start());
            threads.ForEach(thread => thread.Join());

            CollectionAssert.IsEmpty(failures);
        }

        private static byte[] CreatePayload(int value)
        {
            var payload = new byte[value * PayloadLengthFactor];
            payload.AsSpan().Fill((byte)value);
            return payload;
        }

        private static string CheckPayload(ReadOnlySpan<byte> data, string source)
        {
            if (data.Length == 0 || data.Length != data[0] * PayloadLengthFactor) {
                return $"{source}: length {data.Length} does not match the payload value";
            }

            foreach (byte value in data) {
                if (value != data[0]) {
                    return $"{source}: mixed payload values {data[0]} and {value}";
                }
            }

            return null;
        }

        private static void RunPayloadWriter(PdfBuffer buffer, Barrier barrier, ConcurrentQueue<string> failures)
        {
            try {
                barrier.SignalAndWait();
                for (int i = 0; i < ConcurrentIterations; ++i) {
                    buffer.Data = CreatePayload(1 + (i % PayloadMaxValue));
                }
            }
            catch (Exception ex) {
                failures.Enqueue($"writer: {ex}");
            }
        }

        private static void RunPayloadReader(PdfBuffer buffer, Barrier barrier, ConcurrentQueue<string> failures)
        {
            try {
                Span<byte> destination = new byte[PayloadMaxValue * PayloadLengthFactor];

                barrier.SignalAndWait();
                for (int i = 0; i < ConcurrentIterations; ++i) {
                    string failure = CheckPayload(buffer.ToArray(), "ToArray")
                        ?? CheckPayload(destination.Slice(0, buffer.CopyTo(destination)), "CopyTo");

                    if (failure == null && buffer.Length % PayloadLengthFactor != 0) {
                        failure = $"Length: {buffer.Length} is not a payload length";
                    }

                    if (failure == null && buffer[0] == 0) {
                        failure = "indexer: read a zero byte";
                    }

                    if (failure != null) {
                        failures.Enqueue(failure);
                        return;
                    }
                }
            }
            catch (Exception ex) {
                failures.Enqueue($"reader: {ex}");
            }
        }
    }
}
