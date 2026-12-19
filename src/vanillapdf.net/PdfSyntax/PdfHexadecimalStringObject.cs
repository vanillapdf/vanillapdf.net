using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// A hexadecimal string is preferable for arbitrary binary data
    /// </summary>
    public class PdfHexadecimalStringObject : PdfStringObject
    {
        internal PdfHexadecimalStringObjectSafeHandle Handle { get; }

        internal PdfHexadecimalStringObject(PdfHexadecimalStringObjectSafeHandle handle)
        {
            Handle = handle;
        }

        private protected override PdfStringObjectSafeHandle CreateStringHandle() => Handle;

        /// <summary>
        /// Create a new instance of \ref PdfHexadecimalStringObject with default value
        /// </summary>
        /// <returns>New instance of \ref PdfHexadecimalStringObject on success, throws exception on failure</returns>
        public static PdfHexadecimalStringObject Create()
        {
            UInt32 result = NativeMethods.HexadecimalStringObject_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfHexadecimalStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject from specified data in PDF format
        /// </summary>
        /// <param name="value">Handle to \ref PdfBuffer containing data in PDF format</param>
        /// <returns>New instance of \ref PdfHexadecimalStringObject on success, throws exception on failure</returns>
        public static PdfHexadecimalStringObject CreateFromEncodedBuffer(PdfBuffer value)
        {
            UInt32 result = NativeMethods.HexadecimalStringObject_CreateFromEncodedBuffer(value.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfHexadecimalStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject from specified data in PDF format
        /// </summary>
        /// <param name="value">A string containing data in PDF format</param>
        /// <returns>New instance of \ref PdfHexadecimalStringObject on success, throws exception on failure</returns>
        /// <remarks>
        /// The string is marshalled as bytes through the platform ANSI code page (the system code page
        /// on Windows, UTF-8 on Linux and macOS), which is not a PDF text string encoding.
        /// For human readable text use <see cref="CreateFromTextString"/>; for exact bytes use <see cref="CreateFromEncodedBuffer"/>.
        /// </remarks>
        public static PdfHexadecimalStringObject CreateFromEncodedString(string value)
        {
            UInt32 result = NativeMethods.HexadecimalStringObject_CreateFromEncodedString(value, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfHexadecimalStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject from specified data in PDF format
        /// </summary>
        /// <param name="value">Handle to \ref PdfBuffer containing raw data after PDF parsing</param>
        /// <returns>New instance of \ref PdfHexadecimalStringObject on success, throws exception on failure</returns>
        public static PdfHexadecimalStringObject CreateFromDecodedBuffer(PdfBuffer value)
        {
            UInt32 result = NativeMethods.HexadecimalStringObject_CreateFromDecodedBuffer(value.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfHexadecimalStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfLiteralStringObject from specified data in PDF format
        /// </summary>
        /// <param name="value">A string containing raw data after PDF parsing</param>
        /// <returns>New instance of \ref PdfHexadecimalStringObject on success, throws exception on failure</returns>
        /// <remarks>
        /// The string is marshalled as bytes through the platform ANSI code page (the system code page
        /// on Windows, UTF-8 on Linux and macOS), which is not a PDF text string encoding.
        /// For human readable text use <see cref="CreateFromTextString"/>; for exact bytes use <see cref="CreateFromDecodedBuffer"/>.
        /// </remarks>
        public static PdfHexadecimalStringObject CreateFromDecodedString(string value)
        {
            UInt32 result = NativeMethods.HexadecimalStringObject_CreateFromDecodedString(value, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfHexadecimalStringObject(data);
        }

        /// <summary>
        /// Create a new instance of \ref PdfHexadecimalStringObject holding a PDF text string (PDF spec 7.9.2.2)
        /// </summary>
        /// <remarks>
        /// The text is encoded as PDFDocEncoding when every character maps into it and the result
        /// does not start with a byte order mark, and as UTF-16BE with a byte order mark otherwise.
        /// UTF-8 is never produced, so the result is valid in every PDF version.
        /// Read the text back with <see cref="PdfStringObject.TextValue"/>.
        /// </remarks>
        /// <param name="value">Human readable text</param>
        /// <returns>New instance of \ref PdfHexadecimalStringObject on success, throws exception on failure</returns>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="value"/> contains an unpaired surrogate.</exception>
        public static PdfHexadecimalStringObject CreateFromTextString(string value)
        {
            byte[] encoded = PdfTextStringEncoding.Encode(value);
            using (var buffer = PdfBuffer.CreateFromData(encoded)) {
                return CreateFromDecodedBuffer(buffer);
            }
        }

        /// <summary>
        /// Implicit conversion from <see cref="string"/> to <see cref="PdfHexadecimalStringObject"/>.
        /// </summary>
        /// <remarks>
        /// Uses <see cref="CreateFromDecodedString"/>, so the same ANSI marshalling applies.
        /// For human readable text use <see cref="CreateFromTextString"/>.
        /// </remarks>
        public static implicit operator PdfHexadecimalStringObject(string value)
        {
            return CreateFromDecodedString(value);
        }

        /// <summary>
        /// Convert string object to hexadecimal string object
        /// </summary>
        /// <param name="data">Handle to \ref PdfStringObject to be converted</param>
        /// <returns>A new instance of \ref PdfHexadecimalStringObject if the object can be converted, throws exception on failure</returns>
        public static PdfHexadecimalStringObject FromString(PdfStringObject data)
        {
            if (data is PdfHexadecimalStringObject pdfHexadecimalStringObject) {
                return pdfHexadecimalStringObject;
            }

            return new PdfHexadecimalStringObject(data.StringHandle);
        }

        /// <inheritdoc/>

        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }
    }
}
