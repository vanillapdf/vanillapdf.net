using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// Integer objects represent mathematical integers
    /// </summary>
    public class PdfIntegerObject : PdfObject
    {
        internal PdfIntegerObjectSafeHandle Handle { get; }

        internal PdfIntegerObject(PdfIntegerObjectSafeHandle handle)
        {
            Handle = handle;
        }

        private protected override PdfObjectSafeHandle CreateObjectHandle() => Handle;

        /// <summary>
        /// Signed numeric value
        /// </summary>
        public Int64 IntegerValue
        {
            get { return GetIntegerValue(); }
            set { SetIntegerValue(value); }
        }

        /// <summary>
        /// Unsigned numeric value
        /// </summary>
        public UInt64 UnsignedIntegerValue
        {
            get { return GetUnsignedIntegerValue(); }
            set { SetUnsignedIntegerValue(value); }
        }

        /// <summary>
        /// Create a new instance of \ref PdfIntegerObject with default value
        /// </summary>
        /// <returns>New instance of \ref PdfIntegerObject on success, throws exception on failure</returns>
        public static PdfIntegerObject Create()
        {
            UInt32 result = NativeMethods.IntegerObject_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfIntegerObject(data);
        }

        private Int64 GetIntegerValue()
        {
            UInt32 result = NativeMethods.IntegerObject_GetIntegerValue(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return value;
        }

        private void SetIntegerValue(Int64 value)
        {
            UInt32 result = NativeMethods.IntegerObject_SetIntegerValue(Handle, value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private UInt64 GetUnsignedIntegerValue()
        {
            UInt32 result = NativeMethods.IntegerObject_GetUnsignedIntegerValue(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return value;
        }

        private void SetUnsignedIntegerValue(UInt64 value)
        {
            UInt32 result = NativeMethods.IntegerObject_SetUnsignedIntegerValue(Handle, value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Custom conversion to Int64
        /// </summary>
        /// <param name="obj">Handle to object to be converted</param>
        public static implicit operator Int64(PdfIntegerObject obj)
        {
            return obj.IntegerValue;
        }

        /// <summary>
        /// Custom conversion to UInt64
        /// </summary>
        /// <param name="obj">Handle to object to be converted</param>
        public static implicit operator UInt64(PdfIntegerObject obj)
        {
            return obj.UnsignedIntegerValue;
        }

        /// <summary>
        /// Convert object to integer object
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfIntegerObject if the object can be converted, throws exception on failure</returns>
        public static PdfIntegerObject FromObject(PdfObject data)
        {
            return new PdfIntegerObject(data.ObjectHandle);
        }

        /// <summary>
        /// Try to convert object to integer object, returning null if type doesn't match.
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfIntegerObject if the object is an integer, null otherwise</returns>
        public static PdfIntegerObject TryFromObject(PdfObject data)
        {
            var objectType = data.GetObjectType();
            if (objectType != PdfObjectType.Integer && objectType != PdfObjectType.Real) {
                return null;
            }

            return new PdfIntegerObject(data.ObjectHandle);
        }

        /// <inheritdoc/>

        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }
    }
}
