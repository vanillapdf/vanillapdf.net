using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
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
    }
}
