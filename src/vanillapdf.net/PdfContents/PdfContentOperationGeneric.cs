using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfContents
{
    /// <summary>
    /// Unresolved operation often containing unknown operator.
    /// </summary>
    public class PdfContentOperationGeneric : PdfContentOperation
    {
        internal PdfContentOperationGenericSafeHandle Handle { get; }

        internal PdfContentOperationGeneric(PdfContentOperationGenericSafeHandle handle) : base(handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Get operator in the current content stream operation
        /// </summary>
        /// <returns>Handle to content stream operator on success, throws exception on failure</returns>
        public PdfContentOperator GetOperator()
        {
            UInt32 result = NativeMethods.ContentOperationGeneric_GetOperator(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfContentOperator(data);
        }

        /// <summary>
        /// Get number of operands in the current content stream operation
        /// </summary>
        /// <returns>Number of operands on success, throws exception on failure</returns>
        public UInt64 GetOperandsSize()
        {
            UInt32 result = NativeMethods.ContentOperationGeneric_GetOperandsSize(Handle, out UIntPtr data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data.ToUInt64();
        }

        /// <summary>
        /// Get operand at index in the current content stream operation
        /// </summary>
        /// <param name="index">Index of operand to be returned</param>
        /// <returns>Operand at <p>index</p> on success, throws exception on failure</returns>
        public PdfObject GetOperandAt(UInt64 index)
        {
            UInt32 result = NativeMethods.ContentOperationGeneric_GetOperandAt(Handle, new UIntPtr(index), out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfObject(data);
        }

        /// <summary>
        /// Get operand at index in the current content stream operation
        /// </summary>
        /// <typeparam name="T">Type of object the result shall be converted to</typeparam>
        /// <param name="index">Index of operand to be returned</param>
        /// <returns>Operand at <p>index</p> converted to <typeparamref name="T"/> on success, throws exception on failure</returns>
        /// <exception cref="PdfObjectTypeException">Thrown if the operand is not of the expected type.</exception>
        public T GetOperandAtAs<T>(UInt64 index) where T : PdfObject
        {
            var operand = GetOperandAt(index);

            // Same ownership rules as PdfDictionaryObject.FindAs and PdfArrayObject.GetValueAs.
            // GetOperandAt always hands back a plain PdfObject, so this succeeds only when the
            // caller asked for the base type and there is nothing to convert.
            if (operand is T result) {
                return result;
            }

            // Otherwise the operand is only the source of the conversion, which produces its own
            // independently owned handle, and is released here. Leaving it behind sent one
            // undisposed handle to the finalizer per operand of every content operation.
            using (operand) {
                var converted = PdfObjectConverter<T>.TryConvert(operand);
                if (converted != null) {
                    return converted;
                }

                var actualType = operand.GetObjectType();
                throw new PdfObjectTypeException($"Operand at index {index} is {actualType}, expected {typeof(T).Name}.");
            }
        }

        /// <summary>
        /// Convert content operation to a generic type operation
        /// </summary>
        /// <param name="data">Handle to \ref PdfContentOperation to be converted</param>
        /// <returns>A new instance of \ref PdfContentOperationGeneric if the object can be converted, throws exception on failure</returns>
        public static PdfContentOperationGeneric FromContentOperation(PdfContentOperation data)
        {
            return new PdfContentOperationGeneric(data.OperationHandle);
        }

        /// <inheritdoc/>

        public override void Dispose()
        {
            base.Dispose();
            Handle.Dispose();
        }
    }
}
