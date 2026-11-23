using System;
using System.Collections;
using System.Collections.Generic;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfContents.Extensions;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfContents
{
    /// <summary>
    /// Base class for all content objects and operations.
    /// </summary>
    public class PdfContentInstructionCollectionIterator : IDisposable, IEnumerator<PdfContentInstruction>
    {
        internal PdfContentInstructionCollectionIteratorSafeHandle Handle { get; }

        internal PdfContentInstructionCollectionIterator(PdfContentInstructionCollectionIteratorSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Get the current instruction pointed to by the iterator.
        /// </summary>
        /// <returns>The current <see cref="PdfContentInstruction"/>.</returns>
        public PdfContentInstruction GetValue()
        {
            UInt32 result = NativeMethods.ContentInstructionCollectionIterator_GetValue(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            if (LibraryInstance.UpgradePolicy == UpgradePolicy.None) {
                return new PdfContentInstruction(data);
            }

            using (var instruction = new PdfContentInstruction(data)) {
                return instruction.Upgrade();
            }
        }

        /// <summary>
        /// Advance the iterator to the next instruction.
        /// </summary>
        public void Next()
        {
            UInt32 result = NativeMethods.ContentInstructionCollectionIterator_Next(Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Determine whether the iterator points to a valid instruction.
        /// </summary>
        /// <returns><c>true</c> if valid.</returns>
        public bool IsValid()
        {
            UInt32 result = NativeMethods.ContentInstructionCollectionIterator_IsValid(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        /// <inheritdoc/>

        public void Dispose()
        {
            Handle?.Dispose();
        }

        #region IEnumerator

        private bool isFirst = true;

        object IEnumerator.Current => GetValue();
        /// <inheritdoc />
        public PdfContentInstruction Current => GetValue();

        /// <inheritdoc />
        public bool MoveNext()
        {
            if (!IsValid()) {
                return false;
            }

            // HACK: Skip Next() for the first item
            if (isFirst) {
                isFirst = false;
                return true;
            }

            Next();
            return IsValid();
        }

        /// <inheritdoc />
        public void Reset()
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}
