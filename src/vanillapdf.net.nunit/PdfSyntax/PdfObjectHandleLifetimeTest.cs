using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSyntax
{
    /// <summary>
    /// A typed object creates the handle for its base class on first use. These tests cover
    /// concurrent first use, use after dispose, the two-level chain of literal and
    /// hexadecimal strings (string handle, then object handle) in either order, and
    /// wrappers released by the finalizer instead of Dispose.
    /// </summary>
    [TestFixture]
    public class PdfObjectHandleLifetimeTest
    {
        private const int ThreadCount = 8;
        private const int Iterations = 300;
        private const string StringValue = "lazy handle";

        [Test]
        public void TestConcurrentFirstUseOfObjectHandle()
        {
            for (int i = 0; i < Iterations; i++) {
                using var real = PdfRealObject.Create();

                // Every thread is the first to need the object handle of this instance.
                var types = RunConcurrently(ThreadCount, _ => real.GetObjectType());

                foreach (var type in types) {
                    ClassicAssert.AreEqual(PdfObjectType.Real, type);
                }
            }
        }

        [Test]
        public void TestObjectHandleNotCreatedBeforeDispose()
        {
            var real = PdfRealObject.Create();
            real.Dispose();

            // The object handle would be created from the released real handle.
            Assert.Throws<ObjectDisposedException>(() => real.GetObjectType());
        }

        [Test]
        public void TestObjectHandleCreatedBeforeDispose()
        {
            var real = PdfRealObject.Create();
            ClassicAssert.AreEqual(PdfObjectType.Real, real.GetObjectType());
            real.Dispose();

            Assert.Throws<ObjectDisposedException>(() => real.GetObjectType());
        }

        [Test]
        public void TestLiteralStringObjectHandleFirst()
        {
            using var literal = PdfLiteralStringObject.CreateFromDecodedString(StringValue);

            ClassicAssert.AreEqual(PdfObjectType.String, literal.GetObjectType());
            ClassicAssert.AreEqual(PdfStringType.Literal, literal.GetStringType());
            AssertStringValue(literal);
        }

        [Test]
        public void TestLiteralStringStringHandleFirst()
        {
            using var literal = PdfLiteralStringObject.CreateFromDecodedString(StringValue);

            AssertStringValue(literal);
            ClassicAssert.AreEqual(PdfStringType.Literal, literal.GetStringType());
            ClassicAssert.AreEqual(PdfObjectType.String, literal.GetObjectType());
        }

        [Test]
        public void TestHexadecimalStringObjectHandleFirst()
        {
            using var hexadecimal = PdfHexadecimalStringObject.CreateFromDecodedString(StringValue);

            ClassicAssert.AreEqual(PdfObjectType.String, hexadecimal.GetObjectType());
            ClassicAssert.AreEqual(PdfStringType.Hexadecimal, hexadecimal.GetStringType());
            AssertStringValue(hexadecimal);
        }

        [Test]
        public void TestHexadecimalStringStringHandleFirst()
        {
            using var hexadecimal = PdfHexadecimalStringObject.CreateFromDecodedString(StringValue);

            AssertStringValue(hexadecimal);
            ClassicAssert.AreEqual(PdfStringType.Hexadecimal, hexadecimal.GetStringType());
            ClassicAssert.AreEqual(PdfObjectType.String, hexadecimal.GetObjectType());
        }

        [Test]
        public void TestConcurrentFirstUseOfStringChain()
        {
            for (int i = 0; i < Iterations; i++) {
                using var literal = PdfLiteralStringObject.CreateFromDecodedString(StringValue);

                // Even threads need only the string handle, odd threads the object handle,
                // which is created from the string handle.
                var results = RunConcurrently(ThreadCount, index => ReadStringChain(literal, index));

                for (int index = 0; index < results.Length; index++) {
                    object expected = index % 2 == 0 ? PdfStringType.Literal : PdfObjectType.String;
                    ClassicAssert.AreEqual(expected, results[index]);
                }
            }
        }

        [Test]
        public void TestFinalizedWrappersKeepSharedObjectsAlive()
        {
            using var array = PdfArrayObject.Create();

            // The array keeps the native strings alive. The wrappers around them are dropped
            // without Dispose, so the finalizers release their lazily created handles in any order.
            AppendAbandonedStrings(array);
            ReadAbandonedStrings(array);
            CollectGarbage();

            AssertArrayStrings(array);
        }

        [Test]
        public void TestFinalizedWrappersAfterConcurrentFirstUse()
        {
            using var array = PdfArrayObject.Create();
            AppendAbandonedStrings(array);

            // A thread that loses the race releases its own handle, the winner's handle
            // stays with the wrapper and is released by the finalizer.
            ReadAbandonedStringsConcurrently(array);
            CollectGarbage();

            AssertArrayStrings(array);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AppendAbandonedStrings(PdfArrayObject array)
        {
            for (int i = 0; i < Iterations; i++) {
                var str = CreateString(i);

                // Half of them create the string handle before Append creates the object handle.
                if (i % 4 < 2) {
                    str.GetStringType();
                }

                array.Append(str);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ReadAbandonedStrings(PdfArrayObject array)
        {
            for (int i = 0; i < Iterations; i++) {
                var element = array.GetValueAs<PdfStringObject>((ulong)i);

                // Either only the object handle or only the string handle gets created.
                if (i % 2 == 0) {
                    element.GetObjectType();
                } else {
                    ClassicAssert.AreEqual(StringValue + i, element.Value.StringData);
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ReadAbandonedStringsConcurrently(PdfArrayObject array)
        {
            for (int i = 0; i < Iterations; i++) {
                var element = array.GetValueAs<PdfStringObject>((ulong)i);
                RunConcurrently(ThreadCount, _ => element.GetObjectType());
            }
        }

        private static PdfStringObject CreateString(int index)
        {
            if (index % 2 == 0) {
                return PdfLiteralStringObject.CreateFromDecodedString(StringValue + index);
            }

            return PdfHexadecimalStringObject.CreateFromDecodedString(StringValue + index);
        }

        private static void AssertArrayStrings(PdfArrayObject array)
        {
            ClassicAssert.AreEqual(Iterations, array.Count);

            for (int i = 0; i < Iterations; i++) {
                using var element = array.GetValueAs<PdfStringObject>((ulong)i);
                using var value = element.Value;
                ClassicAssert.AreEqual(StringValue + i, value.StringData);
            }
        }

        private static void CollectGarbage()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        private static object ReadStringChain(PdfLiteralStringObject literal, int index)
        {
            if (index % 2 == 0) {
                return literal.GetStringType();
            }

            return literal.GetObjectType();
        }

        private static void AssertStringValue(PdfStringObject str)
        {
            using PdfBuffer value = str.Value;
            ClassicAssert.AreEqual(StringValue, value.StringData);
        }

        /// <summary>
        /// Run the action on separate threads that are released at the same moment,
        /// so their first use of a lazily created handle overlaps as much as possible.
        /// </summary>
        private static T[] RunConcurrently<T>(int threadCount, Func<int, T> action)
        {
            var results = new T[threadCount];
            var errors = new Exception[threadCount];
            var threads = new Thread[threadCount];

            using var barrier = new Barrier(threadCount);
            for (int i = 0; i < threadCount; i++) {
                int index = i;
                threads[i] = new Thread(() => RunAfterBarrier(barrier, action, index, results, errors));
                threads[i].Start();
            }

            foreach (var thread in threads) {
                thread.Join();
            }

            foreach (var error in errors) {
                if (error != null) {
                    ExceptionDispatchInfo.Capture(error).Throw();
                }
            }

            return results;
        }

        private static void RunAfterBarrier<T>(Barrier barrier, Func<int, T> action, int index, T[] results, Exception[] errors)
        {
            barrier.SignalAndWait();

            try {
                results[index] = action(index);
            } catch (Exception ex) {
                errors[index] = ex;
            }
        }
    }
}
