using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit
{
    /// <summary>
    /// Shortcuts for steps that many tests repeat.
    /// Every returned object is owned by the caller and has to be disposed.
    /// </summary>
    internal static class TestExtensions
    {
        /// <summary>
        /// Dispose the object from several threads released at the same time.
        /// </summary>
        public static void DisposeConcurrently(this IDisposable disposable)
        {
            const int threadCount = 8;
            using var barrier = new Barrier(threadCount);

            void Run()
            {
                barrier.SignalAndWait();
                disposable.Dispose();
            }

            var threads = Enumerable.Range(0, threadCount).Select(_ => new Thread(Run)).ToArray();
            Array.ForEach(threads, thread => thread.Start());
            Array.ForEach(threads, thread => thread.Join());
        }

        /// <summary>
        /// Dispose an already disposed object and check that it frees no handle allocated since then.
        /// </summary>
        public static void AssertDisposeKeepsOtherHandles(this IDisposable disposed)
        {
            // The new handles reuse the slot of a handle freed earlier
            var targets = Enumerable.Range(0, 64).Select(_ => new object()).ToArray();
            var handles = targets.Select(GCHandle.Alloc).ToArray();

            disposed.Dispose();

            CollectionAssert.AreEqual(targets, handles.Select(handle => handle.Target));
            Array.ForEach(handles, handle => handle.Free());
        }

        private const string MemoryStreamName = "memoryStream";

        /// <summary>
        /// Open the stream as a file and parse its cross-reference tables.
        /// </summary>
        public static PdfFile OpenInitialized(this PdfInputOutputStream stream)
        {
            var file = PdfFile.OpenStream(stream, MemoryStreamName);
            file.Initialize();
            return file;
        }
    }
}
