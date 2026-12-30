using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfContents
{
    /// <summary>
    /// Stream operation that ends a text object (ET)
    /// </summary>
    /// <remarks>
    /// The parser consumes the ET that closes a \ref PdfContentObjectText, so this operation
    /// is returned only for malformed content, such as an ET without a matching BT.
    /// </remarks>
    public class PdfContentOperationEndText : PdfContentOperation
    {
        internal PdfContentOperationEndTextSafeHandle Handle { get; }

        internal PdfContentOperationEndText(PdfContentOperationEndTextSafeHandle handle) : base(handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create a new end text (ET) operation
        /// </summary>
        /// <returns>New instance of \ref PdfContentOperationEndText on success, throws exception on failure</returns>
        public static PdfContentOperationEndText Create()
        {
            UInt32 result = NativeMethods.ContentOperationEndText_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfContentOperationEndText(data);
        }

        /// <summary>
        /// Convert content operation to end text operation
        /// </summary>
        /// <param name="data">Handle to \ref PdfContentOperation to be converted</param>
        /// <returns>A new instance of \ref PdfContentOperationEndText if the object can be converted, throws exception on failure</returns>
        public static PdfContentOperationEndText FromContentOperation(PdfContentOperation data)
        {
            return new PdfContentOperationEndText(data.OperationHandle);
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }
    }
}
