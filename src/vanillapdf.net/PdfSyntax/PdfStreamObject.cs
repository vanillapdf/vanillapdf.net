using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// Stream object represents compressed data inside document
    /// </summary>
    public class PdfStreamObject : PdfObject
    {
        internal PdfStreamObjectSafeHandle Handle { get; }

        internal PdfStreamObject(PdfStreamObjectSafeHandle handle)
        {
            Handle = handle;
        }

        private protected override PdfObjectSafeHandle CreateObjectHandle() => Handle;

        /// <summary>
        /// Stream object's header dictionary
        /// </summary>
        public PdfDictionaryObject Header
        {
            get { return GetHeader(); }
            set { SetHeader(value); }
        }

        /// <summary>
        /// Decoded data of the stream's body.
        /// When the file is written, the data is encoded with the filters of the header.
        /// </summary>
        public PdfBuffer Body
        {
            get { return GetBody(); }
            set { SetBody(value); }
        }

        /// <summary>
        /// Data of the stream's body as stored in the file: encoded with the filters of the header,
        /// and encrypted when the file is encrypted.
        /// </summary>
        public PdfBuffer BodyRaw
        {
            get { return GetBodyRaw(); }
        }

        /// <summary>
        /// Data of the stream's body encoded with the filters of the header, but never encrypted.
        /// For example the JPEG data of an image with DCTDecode.
        /// </summary>
        /// <remarks>
        /// The assigned data is written as it is. The Filter and DecodeParms entries of the header
        /// must describe it, which is not checked.
        /// </remarks>
        public PdfBuffer BodyEncoded
        {
            get { return GetBodyEncoded(); }
            set { SetBodyEncoded(value); }
        }

        /// <summary>
        /// Create a new instance of \ref PdfStreamObject with default value
        /// </summary>
        /// <returns>New instance of \ref PdfStreamObject on success, throws exception on failure</returns>
        public static PdfStreamObject Create()
        {
            UInt32 result = NativeMethods.StreamObject_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfStreamObject(data);
        }

        private PdfDictionaryObject GetHeader()
        {
            UInt32 result = NativeMethods.StreamObject_GetHeader(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDictionaryObject(value);
        }

        private void SetHeader(PdfDictionaryObject data)
        {
            UInt32 result = NativeMethods.StreamObject_SetHeader(Handle, data.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private PdfBuffer GetBodyRaw()
        {
            UInt32 result = NativeMethods.StreamObject_GetBodyRaw(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(value);
        }

        private PdfBuffer GetBody()
        {
            UInt32 result = NativeMethods.StreamObject_GetBody(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(value);
        }

        private void SetBody(PdfBuffer data)
        {
            UInt32 result = NativeMethods.StreamObject_SetBody(Handle, data.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private PdfBuffer GetBodyEncoded()
        {
            UInt32 result = NativeMethods.StreamObject_GetBodyEncoded(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(value);
        }

        private void SetBodyEncoded(PdfBuffer data)
        {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            UInt32 result = NativeMethods.StreamObject_SetBodyEncoded(Handle, data.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Convert object to stream object
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfStreamObject if the object can be converted, throws exception on failure</returns>
        public static PdfStreamObject FromObject(PdfObject data)
        {
            return new PdfStreamObject(data.ObjectHandle);
        }

        /// <summary>
        /// Try to convert object to stream object, returning null if type doesn't match.
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfStreamObject if the object is a stream, null otherwise</returns>
        public static PdfStreamObject TryFromObject(PdfObject data)
        {
            if (data.GetObjectType() != PdfObjectType.Stream) {
                return null;
            }
            return new PdfStreamObject(data.ObjectHandle);
        }

        /// <inheritdoc/>

        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }
    }
}
