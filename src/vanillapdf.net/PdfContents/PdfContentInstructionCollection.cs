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
    /// A sequence of content instructions to be rendered on a page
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
    public class PdfContentInstructionCollection : IDisposable, IReadOnlyList<PdfContentInstruction>
    {
        internal PdfContentInstructionCollectionSafeHandle Handle { get; }

        internal PdfContentInstructionCollection(PdfContentInstructionCollectionSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Get number of \ref PdfContents.PdfContentInstruction in the current collection
        /// </summary>
        /// <returns>Number of \ref PdfContents.PdfContentInstruction on success, throws exception on failure</returns>
        public UInt64 GetInstructionsSize()
        {
            UInt32 result = NativeMethods.ContentInstructionCollection_GetSize(Handle, out UIntPtr data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data.ToUInt64();
        }

        /// <summary>
        /// Get \ref PdfContents.PdfContentInstruction at index in the current collection
        /// </summary>
        /// <param name="index">Index of \ref PdfContents.PdfContentInstruction to be returned</param>
        /// <returns>Handle to \ref PdfContents.PdfContentInstruction object at <p>index</p> on success, throws exception on failure</returns>
        /// <exception cref="PdfOutOfRangeException">The index is not less than the size. Native checks the index; see the remarks on <see cref="PdfContentInstructionCollection"/>.</exception>
        public PdfContentInstruction At(UInt64 index)
        {
            UInt32 result = NativeMethods.ContentInstructionCollection_At(Handle, new UIntPtr(index), out var data);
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
        /// Append a new instruction to the end of the collection.
        /// </summary>
        /// <param name="instruction">Instruction to append.</param>
        public void Append(PdfContentInstruction instruction)
        {
            UInt32 result = NativeMethods.ContentInstructionCollection_Append(Handle, instruction.InstructionHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Insert a new instruction at the given index.
        /// </summary>
        /// <param name="index">Position where the instruction is inserted.</param>
        /// <param name="instruction">Instruction to insert.</param>
        /// <exception cref="PdfOutOfRangeException">The index is greater than the size; inserting at the size appends. Native checks the index; see the remarks on <see cref="PdfContentInstructionCollection"/>.</exception>
        public void Insert(UInt64 index, PdfContentInstruction instruction)
        {
            UInt32 result = NativeMethods.ContentInstructionCollection_Insert(Handle, new UIntPtr(index), instruction.InstructionHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Remove the instruction at the specified index.
        /// </summary>
        /// <param name="index">Index of the instruction to remove.</param>
        /// <exception cref="PdfOutOfRangeException">The index is not less than the size. Native checks the index; see the remarks on <see cref="PdfContentInstructionCollection"/>.</exception>
        public void Remove(UInt64 index)
        {
            UInt32 result = NativeMethods.ContentInstructionCollection_Remove(Handle, new UIntPtr(index));
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Remove all instructions from the collection.
        /// </summary>
        public void Clear()
        {
            UInt32 result = NativeMethods.ContentInstructionCollection_Clear(Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Get content instruction iterator
        /// </summary>
        /// <returns>Handle to iterator for enumerating content instructions on success, throws exception on failure</returns>
        public PdfContentInstructionCollectionIterator GetIterator()
        {
            UInt32 result = NativeMethods.ContentInstructionCollection_GetIterator(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfContentInstructionCollectionIterator(value);
        }

        /// <inheritdoc/>

        public void Dispose()
        {
            Handle?.Dispose();
        }

        #region IReadOnlyList<PdfContentInstruction>

        /// <summary>
        /// Number of instructions in the collection.
        /// </summary>
        public int Count => GetCount();

        /// <summary>
        /// Get the instruction at the given index.
        /// The returned instruction owns its own handle and must be disposed by the caller.
        /// </summary>
        /// <param name="index">Zero-based index of the instruction.</param>
        /// <exception cref="ArgumentOutOfRangeException">The index is negative, or not less than <see cref="Count"/>.</exception>
        public PdfContentInstruction this[int index] => GetItem(index);

        private int GetCount()
        {
            return (int)GetInstructionsSize();
        }

        private PdfContentInstruction GetItem(int index)
        {
            // Check the IReadOnlyList contract here instead of relying on the native error code for an invalid index
            if (index < 0 || index >= Count) {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            UInt64 indexConverted = MiscUtils.PlatformIntegerConversion(index);
            return At(indexConverted);
        }

        #endregion

        #region IEnumerable<PdfContentInstruction>

        /// <inheritdoc cref="IEnumerable.GetEnumerator" />
        public IEnumerator<PdfContentInstruction> GetEnumerator()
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
