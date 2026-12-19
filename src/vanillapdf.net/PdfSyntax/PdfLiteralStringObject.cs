using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// A literal string is preferable for printable data
    /// </summary>
    public class PdfLiteralStringObject : PdfStringObject
    {
        internal PdfLiteralStringObjectSafeHandle Handle { get; }

        internal PdfLiteralStringObject(PdfLiteralStringObjectSafeHandle handle)
        {
            Handle = handle;
        }

        private protected override PdfStringObjectSafeHandle CreateStringHandle() => Handle;

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject with default value
        /// </summary>
        /// <returns>New instance of \ref PdfLiteralStringObject on success, throws exception on failure</returns>
        public static PdfLiteralStringObject Create()
        {
            UInt32 result = NativeMethods.LiteralStringObject_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfLiteralStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject from specified data in PDF format
        /// </summary>
        /// <param name="value">Handle to \ref PdfBuffer containing data in PDF format</param>
        /// <returns>New instance of \ref PdfLiteralStringObject on success, throws exception on failure</returns>
        public static PdfLiteralStringObject CreateFromEncodedBuffer(PdfBuffer value)
        {
            UInt32 result = NativeMethods.LiteralStringObject_CreateFromEncodedBuffer(value.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfLiteralStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject from specified data in PDF format
        /// </summary>
        /// <param name="value">A string containing data in PDF format</param>
        /// <returns>New instance of \ref PdfLiteralStringObject on success, throws exception on failure</returns>
        /// <remarks>
        /// The string is marshalled as bytes through the platform ANSI code page (the system code page
        /// on Windows, UTF-8 on Linux and macOS), which is not a PDF text string encoding.
        /// For human readable text use <see cref="CreateFromTextString"/>; for exact bytes use <see cref="CreateFromEncodedBuffer"/>.
        /// </remarks>
        public static PdfLiteralStringObject CreateFromEncodedString(string value)
        {
            UInt32 result = NativeMethods.LiteralStringObject_CreateFromEncodedString(value, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfLiteralStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject from specified data in PDF format
        /// </summary>
        /// <param name="value">Handle to \ref PdfBuffer containing raw data after PDF parsing</param>
        /// <returns>New instance of \ref PdfLiteralStringObject on success, throws exception on failure</returns>
        public static PdfLiteralStringObject CreateFromDecodedBuffer(PdfBuffer value)
        {
            UInt32 result = NativeMethods.LiteralStringObject_CreateFromDecodedBuffer(value.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfLiteralStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject from specified data in PDF format
        /// </summary>
        /// <param name="value">A string containing raw data after PDF parsing</param>
        /// <returns>New instance of \ref PdfLiteralStringObject on success, throws exception on failure</returns>
        /// <remarks>
        /// The string is marshalled as bytes through the platform ANSI code page (the system code page
        /// on Windows, UTF-8 on Linux and macOS), which is not a PDF text string encoding.
        /// For human readable text use <see cref="CreateFromTextString"/>; for exact bytes use <see cref="CreateFromDecodedBuffer"/>.
        /// </remarks>
        public static PdfLiteralStringObject CreateFromDecodedString(string value)
        {
            UInt32 result = NativeMethods.LiteralStringObject_CreateFromDecodedString(value, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfLiteralStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject holding a PDF text string (PDF spec 7.9.2.2)
        /// </summary>
        /// <remarks>
        /// The text is encoded as PDFDocEncoding when every character maps into it and the result
        /// does not start with a byte order mark, and as UTF-16BE with a byte order mark otherwise.
        /// UTF-8 is never produced, so the result is valid in every PDF version.
        /// Read the text back with <see cref="PdfStringObject.TextValue"/>.
        /// </remarks>
        /// <param name="value">Human readable text</param>
        /// <returns>New instance of \ref PdfLiteralStringObject on success, throws exception on failure</returns>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="value"/> contains an unpaired surrogate.</exception>
        public static PdfLiteralStringObject CreateFromTextString(string value)
        {
            byte[] encoded = PdfTextStringEncoding.Encode(value);
            using (var buffer = PdfBuffer.CreateFromData(encoded)) {
                return CreateFromDecodedBuffer(buffer);
            }
        }

        /// <summary>
        /// Implicit conversion from <see cref="string"/> to <see cref="PdfLiteralStringObject"/>.
        /// </summary>
        /// <remarks>
        /// Uses <see cref="CreateFromDecodedString"/>, so the same ANSI marshalling applies.
        /// For human readable text use <see cref="CreateFromTextString"/>.
        /// </remarks>
        public static implicit operator PdfLiteralStringObject(string value)
        {
            return CreateFromDecodedString(value);
        }

        /// <summary>
        /// Convert string object to literal string object
        /// </summary>
        /// <param name="data">Handle to \ref PdfStringObject to be converted</param>
        /// <returns>A new instance of \ref PdfLiteralStringObject if the object can be converted, throws exception on failure</returns>
        public static PdfLiteralStringObject FromString(PdfStringObject data)
        {
            // This optimization does have severe side-effects and it's not worth it
            //if (data is PdfLiteralStringObject pdfLiteralStringObject) {
            //    return pdfLiteralStringObject;
            //}

            return new PdfLiteralStringObject(data.StringHandle);
        }

        /// <inheritdoc/>

        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }
    }
}
