using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using vanillapdf.net.PdfSemantics;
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
        /// Save the document into a new in-memory stream.
        /// </summary>
        public static PdfInputOutputStream SaveToMemory(this PdfDocument document)
        {
            var stream = PdfInputOutputStream.CreateFromMemory();
            using var destination = PdfFile.CreateStream(stream, MemoryStreamName);
            document.SaveFile(destination);
            return stream;
        }

        /// <summary>
        /// Open the stream as a file and parse its cross-reference tables.
        /// </summary>
        public static PdfFile OpenInitialized(this PdfInputOutputStream stream)
        {
            var file = PdfFile.OpenStream(stream, MemoryStreamName);
            file.Initialize();
            return file;
        }

        /// <summary>
        /// Get the page with the given one-based number.
        /// </summary>
        public static PdfPageObject GetPage(this PdfDocument document, UInt64 pageNumber)
        {
            using var catalog = document.GetCatalog();
            using var pages = catalog.GetPages();
            return pages.GetPage(pageNumber);
        }

        /// <summary>
        /// Append the annotation to the page's /Annots array, creating the array when the page has none.
        /// </summary>
        public static void AddAnnotation(this PdfPageObject page, PdfAnnotation annotation)
        {
            using var annotations = page.GetAnnotations() ?? PdfPageAnnotations.Create();
            annotations.Append(annotation);
            page.SetAnnotations(annotations);
        }

        /// <summary>
        /// Encode the data for the FlateDecode filter.
        /// </summary>
        public static byte[] EncodeFlate(this byte[] data)
        {
            using var output = new MemoryStream();
            using (var compressor = new ZLibStream(output, CompressionLevel.Optimal)) {
                compressor.Write(data);
            }

            return output.ToArray();
        }

        /// <summary>
        /// Create a rectangle from its lower-left and upper-right corners.
        /// </summary>
        public static PdfRectangle CreateRectangle(double lowerLeftX, double lowerLeftY, double upperRightX, double upperRightY)
        {
            var rectangle = PdfRectangle.Create();
            rectangle.LowerLeftXReal = lowerLeftX;
            rectangle.LowerLeftYReal = lowerLeftY;
            rectangle.UpperRightXReal = upperRightX;
            rectangle.UpperRightYReal = upperRightY;
            return rectangle;
        }
    }
}
