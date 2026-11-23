using System;
using System.Collections;
using System.Collections.Generic;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax.Extensions;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// An array object is a one-dimensional collection of objects arranged sequentially
    /// </summary>
    /// <remarks>
    /// An invalid index is reported differently by the two kinds of members:
    /// <list type="bullet">
    /// <item><description>The <see cref="IList{T}"/> members (<c>this[int]</c>, <see cref="Insert(int, PdfObject)"/>, <see cref="RemoveAt(int)"/>)
    /// check the index themselves and throw <see cref="ArgumentOutOfRangeException"/>, as the interface requires.</description></item>
    /// <item><description>The members that take a <see cref="UInt64"/> index mirror the native API. The native library checks the index
    /// and the error surfaces as <see cref="PdfOutOfRangeException"/>, like any other native error.</description></item>
    /// </list>
    /// </remarks>
    public class PdfArrayObject : PdfObject, IList<PdfObject>
    {
        internal PdfArrayObjectSafeHandle Handle { get; }

        internal PdfArrayObject(PdfArrayObjectSafeHandle handle)
        {
            Handle = handle;
        }

        private protected override PdfObjectSafeHandle CreateObjectHandle() => Handle;

        /// <summary>
        /// Create a new instance of \ref PdfArrayObject with default value
        /// </summary>
        /// <returns>New instance of \ref PdfArrayObject on success, throws exception on failure</returns>
        public static PdfArrayObject Create()
        {
            UInt32 result = NativeMethods.ArrayObject_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfArrayObject(data);
        }

        /// <summary>
        /// Get the number of elements contained in the array.
        /// </summary>
        /// <returns>Number of items in the array.</returns>
        public UInt64 GetSize()
        {
            UInt32 result = NativeMethods.ArrayObject_GetSize(Handle, out UIntPtr data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data.ToUInt64();
        }

        /// <summary>
        /// Retrieve the element located at the specified index.
        /// Returns the upgraded (typed) object with indirect references resolved.
        /// </summary>
        /// <param name="index">Zero based position of the element.</param>
        /// <returns>The element at the provided index.</returns>
        /// <exception cref="PdfOutOfRangeException">The index is not less than <see cref="GetSize"/>. Native checks the index; see the remarks on <see cref="PdfArrayObject"/>.</exception>
        public PdfObject GetValue(UInt64 index)
        {
            UInt32 result = NativeMethods.ArrayObject_GetValue(Handle, new UIntPtr(index), out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            if (LibraryInstance.UpgradePolicy == UpgradePolicy.None) {
                return new PdfObject(data);
            }

            if (LibraryInstance.UpgradePolicy == UpgradePolicy.ResolveOnly) {
                return ResolveRaw(data);
            }

            using (var obj = new PdfObject(data)) {
                return obj.Upgrade();
            }
        }

        /// <summary>
        /// Retrieve an element as a specific derived type.
        /// </summary>
        /// <typeparam name="T">Expected object type.</typeparam>
        /// <param name="index">Zero based position of the element.</param>
        /// <returns>The element converted to <typeparamref name="T"/>.</returns>
        /// <exception cref="PdfObjectTypeException">Thrown if the element is not of the expected type.</exception>
        /// <exception cref="PdfOutOfRangeException">The index is not less than <see cref="GetSize"/>. Native checks the index; see the remarks on <see cref="PdfArrayObject"/>.</exception>
        public T GetValueAs<T>(UInt64 index) where T : PdfObject
        {
            var pdfObject = GetValue(index);

            // Fast path: exact type match - transfer ownership to caller
            if (pdfObject is T result) {
                return result;
            }

            // Slow path: try conversion, then dispose original
            using (pdfObject) {
                var converted = PdfObjectConverter<T>.TryConvert(pdfObject);
                if (converted != null) {
                    return converted;
                }

                var actualType = pdfObject.GetObjectType();
                throw new PdfObjectTypeException($"Element at index {index} is {actualType}, expected {typeof(T).Name}.");
            }
        }

        /// <summary>
        /// Attempt to retrieve an element as a specific derived type.
        /// </summary>
        /// <typeparam name="T">Expected object type.</typeparam>
        /// <param name="index">Zero based position of the element.</param>
        /// <param name="value">The element converted to <typeparamref name="T"/> if type matches.</param>
        /// <returns><c>true</c> if the element is of the expected type.</returns>
        /// <exception cref="PdfOutOfRangeException">The index is not less than <see cref="GetSize"/>. Only the type check returns <c>false</c>; an invalid index still throws.</exception>
        public bool TryGetValueAs<T>(UInt64 index, out T value) where T : PdfObject
        {
            var pdfObject = GetValue(index);

            // Fast path: exact type match - transfer ownership to caller
            if (pdfObject is T result) {
                value = result;
                return true;
            }

            // Slow path: try conversion, then dispose original
            using (pdfObject) {
                value = PdfObjectConverter<T>.TryConvert(pdfObject);
                return value != null;
            }
        }

        /// <summary>
        /// Replace the element at the specified index.
        /// </summary>
        /// <param name="index">Zero based index to replace.</param>
        /// <param name="item">Object to store.</param>
        /// <exception cref="PdfOutOfRangeException">The index is not less than <see cref="GetSize"/>. Native checks the index; see the remarks on <see cref="PdfArrayObject"/>.</exception>
        public void SetValue(UInt64 index, PdfObject item)
        {
            UInt32 result = NativeMethods.ArrayObject_SetValue(Handle, new UIntPtr(index), item.ObjectHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Append an element to the end of the array.
        /// </summary>
        /// <param name="item">Object to append.</param>
        public void Append(PdfObject item)
        {
            UInt32 result = NativeMethods.ArrayObject_Append(Handle, item.ObjectHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Insert an element at the specified index.
        /// </summary>
        /// <param name="index">Zero based index where the item is inserted.</param>
        /// <param name="item">Object to insert.</param>
        /// <exception cref="PdfOutOfRangeException">The index is greater than <see cref="GetSize"/>; inserting at the size appends. Native checks the index; see the remarks on <see cref="PdfArrayObject"/>.</exception>
        public void Insert(UInt64 index, PdfObject item)
        {
            UInt32 result = NativeMethods.ArrayObject_Insert(Handle, new UIntPtr(index), item.ObjectHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Remove the element at the given index.
        /// </summary>
        /// <param name="index">Zero based index of the element to remove.</param>
        /// <returns><c>true</c> if the element existed and was removed; <c>false</c> if the index is not less than <see cref="GetSize"/>.</returns>
        public bool Remove(UInt64 index)
        {
            UInt32 result = NativeMethods.ArrayObject_Remove(Handle, new UIntPtr(index));
            if (result == PdfReturnValues.ERROR_OUT_OF_RANGE) {
                return false;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return true;
        }

        /// <summary>
        /// Remove all elements from the array.
        /// </summary>
        public void Clear()
        {
            UInt32 result = NativeMethods.ArrayObject_Clear(Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Convert object to array object
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfArrayObject if the object can be converted, throws exception on failure</returns>
        public static PdfArrayObject FromObject(PdfObject data)
        {
            return new PdfArrayObject(data.ObjectHandle);
        }

        /// <summary>
        /// Try to convert object to array object, returning null if type doesn't match.
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfArrayObject if the object is an array, null otherwise</returns>
        public static PdfArrayObject TryFromObject(PdfObject data)
        {
            if (data.GetObjectType() != PdfObjectType.Array) {
                return null;
            }

            return new PdfArrayObject(data.ObjectHandle);
        }

        /// <inheritdoc/>

        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }

        #region private helper

        private PdfObject GetValue(int index)
        {
            UInt64 indexConverted = MiscUtils.PlatformIntegerConversion(index);
            return GetValue(indexConverted);
        }

        private void SetValue(int index, PdfObject item)
        {
            UInt64 indexConverted = MiscUtils.PlatformIntegerConversion(index);
            SetValue(indexConverted, item);
        }

        // The IList indexer checks the contract here instead of relying on the native error code for an invalid index.
        // Internal loops call GetValue(int) directly with indices that are already within range.
        private PdfObject GetItem(int index)
        {
            if (index < 0 || index >= Count) {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return GetValue(index);
        }

        private void SetItem(int index, PdfObject item)
        {
            if (index < 0 || index >= Count) {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            SetValue(index, item);
        }

        #endregion

        #region IList<PdfObject>

        /// <inheritdoc/>
        public int Count => (int)GetSize();

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public PdfObject this[int index] { get => GetItem(index); set => SetItem(index, value); }

        /// <inheritdoc/>
        public int IndexOf(PdfObject item)
        {
            for (int i = 0; i < Count; ++i) {
                using (var current = GetValue(i)) {
                    if (item.Equals(current)) {
                        return i;
                    }
                }
            }

            return -1;
        }

        /// <inheritdoc/>
        public void Insert(int index, PdfObject item)
        {
            // Check the IList contract here instead of relying on the native error code for an invalid index.
            // Inserting at Count appends the item.
            if (index < 0 || index > Count) {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            UInt64 indexConverted = MiscUtils.PlatformIntegerConversion(index);
            Insert(indexConverted, item);
        }

        /// <inheritdoc/>
        public void RemoveAt(int index)
        {
            // Check the IList contract here instead of relying on the native error code for an invalid index
            if (index < 0 || index >= Count) {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            UInt64 indexConverted = MiscUtils.PlatformIntegerConversion(index);
            Remove(indexConverted);
        }

        /// <inheritdoc/>
        public void Add(PdfObject item)
        {
            Append(item);
        }

        /// <inheritdoc/>
        public bool Contains(PdfObject item)
        {
            for (int i = 0; i < Count; ++i) {
                using (var current = GetValue(i)) {

                    if (item.Equals(current)) {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public void CopyTo(PdfObject[] array, int arrayIndex)
        {
            for (int i = 0; i < Count; ++i) {
                array[arrayIndex++] = GetValue(i);
            }
        }

        /// <inheritdoc/>
        public bool Remove(PdfObject item)
        {
            for (int i = 0; i < Count; ++i) {
                using (var current = GetValue(i)) {

                    if (item.Equals(current)) {
                        UInt64 indexConverted = MiscUtils.PlatformIntegerConversion(i);
                        return Remove(indexConverted);
                    }
                }
            }

            return false;
        }

        /// <inheritdoc cref="IEnumerable.GetEnumerator" />
        public IEnumerator<PdfObject> GetEnumerator()
        {
            for (int i = 0; i < Count; ++i) {
                yield return GetValue(i);
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            for (int i = 0; i < Count; ++i) {
                yield return GetValue(i);
            }
        }

        #endregion
    }
}
