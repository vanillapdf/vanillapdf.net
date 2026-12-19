using System;
using System.Collections.Generic;
using System.Text;
using vanillapdf.net.Interop;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfUtils
{
    /// <summary>
    /// Utilities for working with PDF text string encodings (PDF spec 7.9.2.2).
    /// </summary>
    public static class PdfTextStringEncoding
    {
        /// <summary>
        /// Detect the encoding of raw text string data by inspecting its byte order mark.
        /// Data without a byte order mark is reported as <see cref="PdfTextStringEncodingType.PDFDocEncoding"/>.
        /// </summary>
        /// <param name="data">Raw bytes of the text string to inspect.</param>
        /// <returns>The detected <see cref="PdfTextStringEncodingType"/>.</returns>
        public static PdfTextStringEncodingType Detect(byte[] data)
        {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            UInt32 result = NativeMethods.TextStringEncoding_Detect(data, new UIntPtr((uint)data.Length), out PdfTextStringEncodingType value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return EnumUtil<PdfTextStringEncodingType>.CheckedCast(value);
        }

        /// <summary>
        /// Convert a single PDFDocEncoding byte (PDF spec Table D.2) to its Unicode code point.
        /// </summary>
        /// <param name="value">The PDFDocEncoding byte to convert.</param>
        /// <returns>The Unicode code point the byte maps to.</returns>
        public static UInt32 PDFDocEncodingByteToUnicode(byte value)
        {
            UInt32 result = NativeMethods.TextStringEncoding_PDFDocEncodingByteToUnicode(value, out UInt32 codepoint);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return codepoint;
        }

        #region Text string conversion

        // U+FFFD REPLACEMENT CHARACTER, which native returns for undefined PDFDocEncoding codes
        private static readonly char ReplacementCharacter = Convert.ToChar(0xFFFD);

        private static readonly byte[] Utf16BigEndianByteOrderMark = { 0xFE, 0xFF };
        private static readonly byte[] Utf8ByteOrderMark = { 0xEF, 0xBB, 0xBF };

        // Strict for encoding: an unpaired surrogate in the input is a caller error
        private static readonly UnicodeEncoding StrictUtf16BigEndian = new UnicodeEncoding(bigEndian: true, byteOrderMark: false, throwOnInvalidBytes: true);

        // The tables come from native, so the binding and native agree on every byte
        private static readonly Lazy<char[]> DecodeTable = new Lazy<char[]>(CreateDecodeTable);
        private static readonly Lazy<Dictionary<char, byte>> EncodeTable = new Lazy<Dictionary<char, byte>>(CreateEncodeTable);

        /// <summary>
        /// Encode a string as PDF text string bytes.
        /// PDFDocEncoding is used when every character maps into it and the result
        /// does not start with a byte order mark; UTF-16BE with a byte order mark otherwise.
        /// UTF-8 is never produced, so the result is valid in every PDF version.
        /// </summary>
        /// <param name="value">The text to encode.</param>
        /// <returns>The encoded bytes.</returns>
        internal static byte[] Encode(string value)
        {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            if (TryEncodePdfDocEncoding(value, out byte[] encoded) && !StartsWithByteOrderMark(encoded)) {
                return encoded;
            }

            return EncodeUtf16BigEndian(value);
        }

        /// <summary>
        /// Decode PDF text string bytes, detecting PDFDocEncoding, UTF-16BE or UTF-8 by the byte order mark.
        /// </summary>
        /// <param name="data">The raw bytes of the text string.</param>
        /// <returns>The decoded text.</returns>
        internal static string Decode(byte[] data)
        {
            if (data == null) {
                throw new ArgumentNullException(nameof(data));
            }

            PdfTextStringEncodingType encoding = Detect(data);
            switch (encoding) {
                case PdfTextStringEncodingType.UTF16BE:
                    return DecodeWithoutByteOrderMark(Encoding.BigEndianUnicode, data, Utf16BigEndianByteOrderMark.Length);
                case PdfTextStringEncodingType.UTF8:
                    return DecodeWithoutByteOrderMark(Encoding.UTF8, data, Utf8ByteOrderMark.Length);
                case PdfTextStringEncodingType.PDFDocEncoding:
                    return DecodePdfDocEncoding(data);
                default:
                    throw new PdfManagedException($"Unsupported text string encoding: {encoding}");
            }
        }

        private static bool TryEncodePdfDocEncoding(string value, out byte[] encoded)
        {
            Dictionary<char, byte> table = EncodeTable.Value;

            encoded = new byte[value.Length];
            for (int i = 0; i < value.Length; ++i) {
                if (!table.TryGetValue(value[i], out byte mapped)) {
                    return false;
                }

                encoded[i] = mapped;
            }

            return true;
        }

        private static byte[] EncodeUtf16BigEndian(string value)
        {
            int byteOrderMarkLength = Utf16BigEndianByteOrderMark.Length;

            int textLength;
            try {
                textLength = StrictUtf16BigEndian.GetByteCount(value);
            } catch (EncoderFallbackException ex) {
                throw new ArgumentException("The text contains an unpaired surrogate.", nameof(value), ex);
            }

            byte[] encoded = new byte[byteOrderMarkLength + textLength];
            Array.Copy(Utf16BigEndianByteOrderMark, encoded, byteOrderMarkLength);
            StrictUtf16BigEndian.GetBytes(value, 0, value.Length, encoded, byteOrderMarkLength);

            return encoded;
        }

        private static string DecodePdfDocEncoding(byte[] data)
        {
            char[] table = DecodeTable.Value;

            var chars = new char[data.Length];
            for (int i = 0; i < data.Length; ++i) {
                chars[i] = table[data[i]];
            }

            return new string(chars);
        }

        private static string DecodeWithoutByteOrderMark(Encoding encoding, byte[] data, int byteOrderMarkLength)
        {
            return encoding.GetString(data, byteOrderMarkLength, data.Length - byteOrderMarkLength);
        }

        private static bool StartsWithByteOrderMark(byte[] data)
        {
            return StartsWith(data, Utf16BigEndianByteOrderMark) || StartsWith(data, Utf8ByteOrderMark);
        }

        private static bool StartsWith(byte[] data, byte[] prefix)
        {
            if (data.Length < prefix.Length) {
                return false;
            }

            for (int i = 0; i < prefix.Length; ++i) {
                if (data[i] != prefix[i]) {
                    return false;
                }
            }

            return true;
        }

        private static char[] CreateDecodeTable()
        {
            var table = new char[256];
            for (int i = 0; i < table.Length; ++i) {
                byte code = Convert.ToByte(i);
                UInt32 codepoint = PDFDocEncodingByteToUnicode(code);

                // Every PDFDocEncoding character is in the BMP; Convert throws if native ever returns one outside it
                table[i] = Convert.ToChar(codepoint);
            }

            return table;
        }

        private static Dictionary<char, byte> CreateEncodeTable()
        {
            char[] decodeTable = DecodeTable.Value;

            var table = new Dictionary<char, byte>();
            for (int i = 0; i < decodeTable.Length; ++i) {
                char character = decodeTable[i];

                // Undefined codes come back as U+FFFD
                if (character == ReplacementCharacter) {
                    continue;
                }

                if (!table.ContainsKey(character)) {
                    table.Add(character, Convert.ToByte(i));
                }
            }

            return table;
        }

        #endregion
    }
}
