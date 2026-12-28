using System;
using System.Collections;
using System.Collections.Generic;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// The cross-reference table contains information that permits random access to indirect objects within the file
    /// </summary>
    public class PdfXref : IDisposable, IEnumerable<PdfXrefEntry>
    {
        internal PdfXrefSafeHandle Handle { get; }

        internal PdfXref(PdfXrefSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Get cross-reference table meta-data dictionary
        /// </summary>
        /// <returns>Handle to dictionary associated with cross-reference section on success, throws exception on failure</returns>
        public PdfDictionaryObject GetTrailerDictionary()
        {
            UInt32 result = NativeMethods.Xref_GetTrailerDictionary(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDictionaryObject(value);
        }

        /// <summary>
        /// Get the value of the startxref keyword that follows this section.
        /// </summary>
        /// <remarks>
        /// It is known only for sections the library has written or rebuilt. For the sections of a parsed
        /// file it is -1, use <see cref="GetOffset"/> for their position.
        /// </remarks>
        /// <returns>Offset of the cross-reference section on success, throws exception on failure</returns>
        public Int64 GetLastXrefOffset()
        {
            UInt32 result = NativeMethods.Xref_GetLastXrefOffset(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return value;
        }

        /// <summary>
        /// Get the byte offset of this cross-reference section in the file.
        /// </summary>
        /// <remarks>
        /// For a cross-reference table it is the offset of the xref keyword, for a cross-reference stream
        /// the offset of its object. Each section of an incrementally updated file has its own offset.
        /// </remarks>
        /// <returns>Offset of the section, or -1 if the section does not come from the file, throws exception on failure</returns>
        public Int64 GetOffset()
        {
            UInt32 result = NativeMethods.Xref_GetOffset(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return value;
        }

        /// <summary>
        /// Get cross-reference entry iterator
        /// </summary>
        /// <returns>Handle to iterator for enumerating cross-reference entries on success, throws exception on failure</returns>
        public PdfXrefIterator GetIterator()
        {
            UInt32 result = NativeMethods.Xref_GetIterator(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfXrefIterator(value);
        }

        /// <inheritdoc/>

        public void Dispose()
        {
            Handle?.Dispose();
        }

        #region IEnumerable<PdfXrefEntry>

        /// <inheritdoc cref="IEnumerable.GetEnumerator" />
        public IEnumerator<PdfXrefEntry> GetEnumerator()
        {
            return GetIterator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetIterator();
        }

        #endregion
    }
}
