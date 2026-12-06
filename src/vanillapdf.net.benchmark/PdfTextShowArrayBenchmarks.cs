using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfContents;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.Utils;

namespace vanillapdf.net.benchmark
{
    /// <summary>
    /// Reads every element of every TJ (show text array) operand in a document:
    /// the numbers as values and the strings as bytes.
    ///
    /// The public API variants show what a consumer pays today. The raw variant
    /// calls the same native functions on plain pointers, with no SafeHandle, no
    /// typed wrapper and no byte[] copy, so the gap between them is the managed
    /// overhead the binding could remove without any native change.
    /// </summary>
    [MemoryDiagnoser]
    public partial class PdfTextShowArrayBenchmarks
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

        [GlobalSetup(Targets = new[] { nameof(PublicApi_Manual), nameof(Raw) })]
        public void SetupNone() => Setup(UpgradePolicy.None);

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

        /// <summary>
        /// Untyped elements converted by hand, string bytes copied to byte[].
        /// </summary>
        [Benchmark]
        public double PublicApi_Manual()
        {
            double sum = 0;
            foreach (var array in _arrays) {
                var size = array.GetSize();
                for (ulong i = 0; i < size; i++) {
                    using var element = array.GetValue(i);
                    sum += ReadManual(element);
                }
            }

            return sum;
        }

        private static double ReadManual(PdfObject element)
        {
            switch (element.GetObjectType()) {
                case PdfObjectType.Real: {
                    using var real = PdfRealObject.FromObject(element);
                    return real.Value;
                }
                case PdfObjectType.Integer: {
                    using var integer = PdfIntegerObject.FromObject(element);
                    return integer.IntegerValue;
                }
                case PdfObjectType.String: {
                    using var str = PdfStringObject.FromObject(element);
                    return ReadStringLength(str);
                }
                default:
                    return 0;
            }
        }

        private static double ReadStringLength(PdfStringObject str)
        {
            using var buffer = str.Value;
            return buffer.Data.Length;
        }

        /// <summary>
        /// The same native calls on raw pointers: no SafeHandle, no wrapper, a span over the native buffer.
        /// </summary>
        [Benchmark]
        public unsafe double Raw()
        {
            double sum = 0;
            foreach (var array in _arrays) {
                var arrayHandle = array.Handle.DangerousGetHandle();
                RawCheck(RawArrayObject_GetSize(arrayHandle, out var size));

                for (nuint i = 0; i < size; i++) {
                    RawCheck(RawArrayObject_GetValue(arrayHandle, i, out var element));
                    sum += RawRead(element);
                    RawObject_Release(element);
                }
            }

            return sum;
        }

        private static unsafe double RawRead(IntPtr element)
        {
            RawCheck(RawObject_GetObjectType(element, out var type));
            switch (type) {
                case PdfObjectType.Real: {
                    RawCheck(RawRealObject_FromObject(element, out var real));
                    RawCheck(RawRealObject_GetValue(real, out var value));
                    RawRealObject_Release(real);
                    return value;
                }
                case PdfObjectType.Integer: {
                    RawCheck(RawIntegerObject_FromObject(element, out var integer));
                    RawCheck(RawIntegerObject_GetIntegerValue(integer, out var value));
                    RawIntegerObject_Release(integer);
                    return value;
                }
                case PdfObjectType.String: {
                    RawCheck(RawStringObject_FromObject(element, out var str));
                    RawCheck(RawStringObject_GetValue(str, out var buffer));
                    RawCheck(RawBuffer_GetData(buffer, out var data, out var length));
                    var bytes = new ReadOnlySpan<byte>(data, (int)length);
                    double result = bytes.Length;
                    RawBuffer_Release(buffer);
                    RawStringObject_Release(str);
                    return result;
                }
                default:
                    return 0;
            }
        }

        private static void RawCheck(uint result)
        {
            if (result != 0) {
                throw new InvalidOperationException($"Native call failed: {result}");
            }
        }

        #region Raw imports

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "ArrayObject_GetSize")]
        private static partial uint RawArrayObject_GetSize(IntPtr handle, out nuint size);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "ArrayObject_GetValue")]
        private static partial uint RawArrayObject_GetValue(IntPtr handle, nuint index, out IntPtr value);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "Object_GetObjectType")]
        [SuppressGCTransition]
        private static partial uint RawObject_GetObjectType(IntPtr handle, out PdfObjectType type);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "Object_Release")]
        private static partial uint RawObject_Release(IntPtr handle);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "RealObject_FromObject")]
        private static partial uint RawRealObject_FromObject(IntPtr handle, out IntPtr real);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "RealObject_GetValue")]
        private static partial uint RawRealObject_GetValue(IntPtr handle, out double value);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "RealObject_Release")]
        private static partial uint RawRealObject_Release(IntPtr handle);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "IntegerObject_FromObject")]
        private static partial uint RawIntegerObject_FromObject(IntPtr handle, out IntPtr integer);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "IntegerObject_GetIntegerValue")]
        private static partial uint RawIntegerObject_GetIntegerValue(IntPtr handle, out long value);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "IntegerObject_Release")]
        private static partial uint RawIntegerObject_Release(IntPtr handle);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "StringObject_FromObject")]
        [SuppressGCTransition]
        private static partial uint RawStringObject_FromObject(IntPtr handle, out IntPtr str);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "StringObject_GetValue")]
        private static partial uint RawStringObject_GetValue(IntPtr handle, out IntPtr buffer);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "StringObject_Release")]
        private static partial uint RawStringObject_Release(IntPtr handle);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "Buffer_GetData")]
        [SuppressGCTransition]
        private static unsafe partial uint RawBuffer_GetData(IntPtr handle, out byte* data, out nuint size);

        [LibraryImport(NativeMethods.LibraryName, EntryPoint = "Buffer_Release")]
        private static partial uint RawBuffer_Release(IntPtr handle);

        #endregion
    }
}
