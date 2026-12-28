using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfContents
{
    /// <summary>
    /// Stream operation that begins a text object (BT)
    /// </summary>
    /// <remarks>
    /// The parser groups a well-formed text object into a \ref PdfContentObjectText, so this
    /// operation is returned only for malformed content, such as a nested BT inside an open text object.
    /// </remarks>
    public class PdfContentOperationBeginText : PdfContentOperation
    {
        internal PdfContentOperationBeginTextSafeHandle Handle { get; }

        internal PdfContentOperationBeginText(PdfContentOperationBeginTextSafeHandle handle) : base(handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create a new begin text (BT) operation
        /// </summary>
        /// <returns>New instance of \ref PdfContentOperationBeginText on success, throws exception on failure</returns>
        public static PdfContentOperationBeginText Create()
        {
            UInt32 result = NativeMethods.ContentOperationBeginText_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfContentOperationBeginText(data);
        }

        /// <summary>
        /// Convert content operation to begin text operation
        /// </summary>
        /// <param name="data">Handle to \ref PdfContentOperation to be converted</param>
        /// <returns>A new instance of \ref PdfContentOperationBeginText if the object can be converted, throws exception on failure</returns>
        public static PdfContentOperationBeginText FromContentOperation(PdfContentOperation data)
        {
            return new PdfContentOperationBeginText(data.OperationHandle);
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }
    }
}
