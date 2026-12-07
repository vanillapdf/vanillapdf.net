using System;
using System.Collections.Generic;
using System.IO;
using BenchmarkDotNet.Attributes;
using vanillapdf.net.PdfContents;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.Utils;

namespace vanillapdf.net.benchmark
{
    /// <summary>
    /// Reads every element of every TJ (show text array) operand in a document
    /// through the public API: the numbers as values and the strings as bytes.
    /// </summary>
    [MemoryDiagnoser]
    public class PdfTextShowArrayBenchmarks
    {
        private const string PdfFileName = "Resources/19005-1_FAQ.PDF";

        private PdfFile _file;
        private PdfDocument _document;
        private readonly List<PdfArrayObject> _arrays = new List<PdfArrayObject>();
        private readonly List<PdfContentObjectText> _textObjects = new List<PdfContentObjectText>();
        private UpgradePolicy _originalPolicy;

        // The upgrade policy is global, so each benchmark sets it once in its own setup
        // instead of inside the measured method.

        [GlobalSetup(Target = nameof(PublicApi_Single))]
        public void SetupSingle() => Setup(UpgradePolicy.Single);

        [GlobalSetup(Target = nameof(PublicApi_Full))]
        public void SetupFull() => Setup(UpgradePolicy.Full);

        private void Setup(UpgradePolicy policy)
        {
            _originalPolicy = LibraryInstance.UpgradePolicy;

            var pdfPath = Path.Combine(AppContext.BaseDirectory, PdfFileName);
            _file = PdfFile.Open(pdfPath);
            _file.Initialize();
            _document = PdfDocument.OpenFile(_file);

            // Finding the TJ operations relies on typed instructions and operations
            LibraryInstance.UpgradePolicy = UpgradePolicy.Full;
            CollectArrays();
            LibraryInstance.UpgradePolicy = policy;
        }

        private void CollectArrays()
        {
            using var catalog = _document.GetCatalog();
            using var tree = catalog.GetPages();
            var pageCount = tree.GetPageCount();

            int elements = 0;
            for (ulong pageNumber = 1; pageNumber <= pageCount; pageNumber++) {
                using var page = tree.GetPage(pageNumber);
                using var contents = page.GetContents();
                using var instructions = contents.GetInstructionCollection();
                var instructionCount = instructions.GetInstructionsSize();

                for (ulong i = 0; i < instructionCount; i++) {
                    var instruction = instructions.At(i);
                    if (instruction is PdfContentObjectText text) {
                        CollectArrays(text, ref elements);
                        _textObjects.Add(text);
                        continue;
                    }

                    instruction.Dispose();
                }
            }

            Console.WriteLine($"// TJ arrays: {_arrays.Count}, elements: {elements}");
        }

        private void CollectArrays(PdfContentObjectText text, ref int elements)
        {
            var operationCount = text.GetOperationsSize();
            for (ulong i = 0; i < operationCount; i++) {
                using var operation = text.GetOperationAt(i);
                if (operation is PdfContentOperationTextShowArray showArray) {
                    var array = showArray.Value;
                    elements += (int)array.GetSize();
                    _arrays.Add(array);
                }
            }
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            foreach (var array in _arrays) {
                array.Dispose();
            }

            foreach (var text in _textObjects) {
                text.Dispose();
            }

            _document?.Dispose();
            _file?.Dispose();

            LibraryInstance.UpgradePolicy = _originalPolicy;
        }

        /// <summary>
        /// Typed elements through the default upgrade policy (strings stay <see cref="PdfStringObject"/>),
        /// string bytes copied to byte[].
        /// </summary>
        [Benchmark(Baseline = true)]
        public double PublicApi_Single() => ReadUpgradedArrays();

        /// <summary>
        /// Typed elements through the full upgrade policy (strings become literal or hexadecimal
        /// string objects), string bytes copied to byte[].
        /// </summary>
        [Benchmark]
        public double PublicApi_Full() => ReadUpgradedArrays();

        private double ReadUpgradedArrays()
        {
            double sum = 0;
            foreach (var array in _arrays) {
                var size = array.GetSize();
                for (ulong i = 0; i < size; i++) {
                    using var element = array.GetValue(i);
                    sum += ReadUpgraded(element);
                }
            }

            return sum;
        }

        private static double ReadUpgraded(PdfObject element)
        {
            if (element is PdfRealObject real) return real.Value;
            if (element is PdfIntegerObject integer) return integer.IntegerValue;
            if (element is PdfStringObject str) return ReadStringLength(str);
            return 0;
        }

        private static double ReadStringLength(PdfStringObject str)
        {
            using var buffer = str.Value;
            return buffer.Data.Length;
        }
    }
}
