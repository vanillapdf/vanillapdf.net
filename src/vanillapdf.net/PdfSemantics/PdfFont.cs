using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// Base class for all fonts in to representable inside a PDF document.
    /// </summary>
    public class PdfFont : IDisposable
    {
        internal PdfFontSafeHandle FontHandle { get; }

        internal PdfFont(PdfFontSafeHandle handle)
        {
            FontHandle = handle;
        }

        /// <summary>
        /// Create instance of PdfFont from associated PdfDictionaryObject
        /// </summary>
        /// <param name="dictionary">Backend PdfDictionaryObject containing the data for PdfFont</param>
        /// <returns>New instance of PdfFont on success, throws exception on failure</returns>
        public static PdfFont CreateFromObject(PdfDictionaryObject dictionary)
        {
            UInt32 result = NativeMethods.Font_CreateFromObject(dictionary.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfFont(data);
        }

        /// <summary>
        /// Get derived type of current object
        /// </summary>
        /// <returns>Type of derived object on success, throws exception on failure</returns>
        public PdfFontType GetFontType()
        {
            UInt32 result = NativeMethods.Font_GetFontType(FontHandle, out PdfFontType data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return EnumUtil<PdfFontType>.CheckedCast(data);
        }

        /// <summary>
        /// A stream containing a CMap file that maps character codes to Unicode values
        /// (see 9.10, "Extraction of Text Content").
        /// </summary>
        /// <returns>New instance of PdfUnicodeCharacterMap on success, throws exception on failure</returns>
        public PdfUnicodeCharacterMap GetUnicodeMap()
        {
            UInt32 result = NativeMethods.Font_GetUnicodeMap(FontHandle, out var data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfUnicodeCharacterMap(data);
        }

        /// <inheritdoc/>

        public virtual void Dispose()
        {
            FontHandle?.Dispose();
        }
    }
}
