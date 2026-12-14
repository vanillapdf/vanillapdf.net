using System;
using System.Collections;
using System.Collections.Generic;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// An array of annotation dictionaries that shall contain indirect
    /// references to all \ref PdfAnnotation associated with the page.
    /// </summary>
    /// <remarks>
    /// An invalid index is reported differently by the two kinds of members:
    /// <list type="bullet">
    /// <item><description>The <see cref="IReadOnlyList{T}"/> indexer checks the index itself and throws
    /// <see cref="ArgumentOutOfRangeException"/>, as the interface requires.</description></item>
    /// <item><description>The members that take a <see cref="UInt64"/> index mirror the native API. The native library checks the index
    /// and the error surfaces as <see cref="PdfOutOfRangeException"/>, like any other native error.</description></item>
    /// </list>
    /// </remarks>
    public class PdfPageAnnotations : IDisposable, IReadOnlyList<PdfAnnotation>
    {
        internal PdfPageAnnotationsSafeHandle Handle { get; }

        internal PdfPageAnnotations(PdfPageAnnotationsSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Get number of page annotations in the current \ref PdfPageObject
        /// </summary>
        /// <returns>Number of page annotations on success, throws exception on failure</returns>
        public UInt64 GetSize()
        {
            UInt32 result = NativeMethods.PageAnnotations_GetSize(Handle, out UIntPtr data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data.ToUInt64();
        }

        /// <summary>
        /// Create a new empty annotation collection.
        /// </summary>
        public static PdfPageAnnotations Create()
        {
            UInt32 result = NativeMethods.PageAnnotations_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
            return new PdfPageAnnotations(data);
        }

        /// <summary>
        /// Get page annotation at index in the current \ref PdfPageObject
        /// </summary>
        /// <param name="index">Index of page annotation to be returned</param>
        /// <returns>Handle to page annotation object at <p>index</p> on success, throws exception on failure</returns>
        /// <exception cref="PdfOutOfRangeException">The index is not less than the size. Native checks the index; see the remarks on <see cref="PdfPageAnnotations"/>.</exception>
        public PdfAnnotation At(UInt64 index)
        {
            UInt32 result = NativeMethods.PageAnnotations_At(Handle, new UIntPtr(index), out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfAnnotation(data);
        }

        /// <summary>
        /// Append an annotation to the collection.
        /// </summary>
        /// <param name="annotation">The annotation to append.</param>
        public void Append(PdfAnnotation annotation)
        {
            UInt32 result = NativeMethods.PageAnnotations_Append(Handle, annotation.AnnotationHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Remove an annotation from the collection at the specified position.
        /// </summary>
        /// <param name="index">Position of the element to remove.</param>
        /// <exception cref="PdfOutOfRangeException">The index is not less than the size. Native checks the index; see the remarks on <see cref="PdfPageAnnotations"/>.</exception>
        public void Remove(UInt64 index)
        {
            UInt32 result = NativeMethods.PageAnnotations_Remove(Handle, new UIntPtr(index));
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <inheritdoc/>

        public void Dispose()
        {
            Handle?.Dispose();
        }

        #region IReadOnlyList<PdfAnnotation>

        /// <summary>
        /// Number of annotations in the collection.
        /// </summary>
        public int Count => GetCount();

        /// <summary>
        /// Get the annotation at the given index.
        /// The returned annotation owns its own handle and must be disposed by the caller.
        /// </summary>
        /// <param name="index">Zero-based index of the annotation.</param>
        /// <exception cref="ArgumentOutOfRangeException">The index is negative, or not less than <see cref="Count"/>.</exception>
        public PdfAnnotation this[int index] => GetItem(index);

        private int GetCount()
        {
            return (int)GetSize();
        }

        private PdfAnnotation GetItem(int index)
        {
            // Check the IReadOnlyList contract here instead of relying on the native error code for an invalid index
            if (index < 0 || index >= Count) {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            UInt64 indexConverted = MiscUtils.PlatformIntegerConversion(index);
            return At(indexConverted);
        }

        #endregion

        #region IEnumerable<PdfAnnotation>

        /// <summary>
        /// Enumerate the annotations in the collection.
        /// Each returned annotation owns its own handle and must be disposed by the caller.
        /// </summary>
        public IEnumerator<PdfAnnotation> GetEnumerator()
        {
            UInt64 size = GetSize();
            for (UInt64 i = 0; i < size; ++i) {
                yield return At(i);
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
