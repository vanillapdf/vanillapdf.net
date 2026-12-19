using System;
using System.Text;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// A name object is an atomic symbol uniquely defined by a sequence of characters
    /// </summary>
    public class PdfNameObject : PdfObject, IEquatable<PdfNameObject>
    {
        // PDF 1.7 Annex C: the longest name every PDF 1.x reader must support
        private const int MaxNameLength = 127;

        // Strict for encoding: an unpaired surrogate in the input is a caller error
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        internal PdfNameObjectSafeHandle Handle { get; }

        internal PdfNameObject(PdfNameObjectSafeHandle handle)
        {
            Handle = handle;
        }

        private protected override PdfObjectSafeHandle CreateObjectHandle() => Handle;

        /// <summary>
        /// Bytes of the name, without the leading solidus and without <c>#xx</c> escapes.
        /// </summary>
        /// <remarks>
        /// Set it to control the bytes in full; use <see cref="CreateFromText"/> for text.
        /// </remarks>
        public PdfBuffer Value
        {
            get { return GetValue(); }
            set { SetValue(value); }
        }

        /// <summary>
        /// Text of the name. The bytes are decoded as UTF-8, as PDF spec 7.3.5 specifies for names.
        /// </summary>
        /// <remarks>
        /// Bytes that are not valid UTF-8, such as names written by older producers in a
        /// single-byte code page, decode to U+FFFD, so the result does not always convert back
        /// to the same name. To look up an entry, use the <see cref="PdfNameObject"/> read from
        /// the file, or compare <see cref="Value"/>, which keeps the exact bytes.
        /// </remarks>
        public string TextValue
        {
            get { return GetTextValue(); }
        }

        /// <summary>
        /// Hash value calculated from the name string.
        /// </summary>
        public override UInt64 Hash
        {
            get { return GetHash(); }
        }

        /// <summary>
        /// Create a new instance of \ref PdfNameObject with default value
        /// </summary>
        /// <returns>New instance of \ref PdfNameObject on success, throws exception on failure</returns>
        public static PdfNameObject Create()
        {
            UInt32 result = NativeMethods.NameObject_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfNameObject(data);
        }

        /// <summary>
        /// Create a <see cref="PdfNameObject"/> from a raw encoded string value.
        /// </summary>
        /// <param name="data">Encoded string representation.</param>
        /// <returns>Newly created name object.</returns>
        /// <remarks>
        /// The string is marshalled as bytes through the platform ANSI code page (the system code page
        /// on Windows, UTF-8 on Linux and macOS). For a name with non-ASCII characters use
        /// <see cref="CreateFromText"/>.
        /// </remarks>
        public static PdfNameObject CreateFromEncodedString(string data)
        {
            UInt32 result = NativeMethods.NameObject_CreateFromEncodedString(data, out var handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfNameObject(handle);
        }

        /// <summary>
        /// Create a <see cref="PdfNameObject"/> from a decoded string value.
        /// </summary>
        /// <param name="data">Decoded string representation.</param>
        /// <returns>Newly created name object.</returns>
        /// <remarks>
        /// The string is marshalled as bytes through the platform ANSI code page (the system code page
        /// on Windows, UTF-8 on Linux and macOS). For a name with non-ASCII characters use
        /// <see cref="CreateFromText"/>.
        /// </remarks>
        public static PdfNameObject CreateFromDecodedString(string data)
        {
            UInt32 result = NativeMethods.NameObject_CreateFromDecodedString(data, out var handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfNameObject(handle);
        }

        /// <summary>
        /// Create a <see cref="PdfNameObject"/> from text. The bytes of the name are the UTF-8
        /// encoding of the text, as PDF spec 7.3.5 specifies for names.
        /// </summary>
        /// <remarks>
        /// UTF-8 names are valid in every PDF version. Bytes outside the regular ASCII
        /// characters are written as <c>#xx</c> escapes when the file is saved.
        /// Read the text back with <see cref="TextValue"/>.
        /// </remarks>
        /// <param name="value">Name without the leading solidus, for example <c>Fönt</c>.</param>
        /// <returns>Newly created name object.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="value"/> contains U+0000 or an unpaired surrogate, or its UTF-8 encoding
        /// is longer than 127 bytes, the name length every PDF 1.x reader must support (PDF 1.7 Annex C).
        /// </exception>
        public static PdfNameObject CreateFromText(string value)
        {
            byte[] utf8Bytes = GetTextBytes(value);

            using (var buffer = PdfBuffer.CreateFromData(utf8Bytes)) {
                var name = Create();
                name.Value = buffer;
                return name;
            }
        }

        private static byte[] GetTextBytes(string value)
        {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            // A name cannot contain a NUL byte (PDF spec 7.3.5). Native accepts one today,
            // so check here until native rejects it on every path.
            if (value.IndexOf('\0') >= 0) {
                throw new ArgumentException("A name cannot contain U+0000.", nameof(value));
            }

            byte[] utf8Bytes;
            try {
                utf8Bytes = StrictUtf8.GetBytes(value);
            } catch (EncoderFallbackException ex) {
                throw new ArgumentException("The name contains an unpaired surrogate.", nameof(value), ex);
            }

            if (utf8Bytes.Length > MaxNameLength) {
                throw new ArgumentException($"The UTF-8 encoding of the name is {utf8Bytes.Length} bytes; the limit is {MaxNameLength}.", nameof(value));
            }

            return utf8Bytes;
        }

        private string GetTextValue()
        {
            using (var value = GetValue()) {
                return Encoding.UTF8.GetString(value.Data);
            }
        }

        private PdfBuffer GetValue()
        {
            UInt32 result = NativeMethods.NameObject_GetValue(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(data);
        }

        private void SetValue(PdfBuffer data)
        {
            UInt32 result = NativeMethods.NameObject_SetValue(Handle, data.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private UInt64 GetHash()
        {
            UInt32 result = NativeMethods.NameObject_Hash(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data.ToUInt64();
        }

        /// <summary>
        /// Implicit conversion from <see cref="string"/> to <see cref="PdfNameObject"/>.
        /// </summary>
        /// <remarks>
        /// Uses <see cref="CreateFromDecodedString"/>, so the same ANSI marshalling applies.
        /// For a name with non-ASCII characters use <see cref="CreateFromText"/>.
        /// </remarks>
        public static implicit operator PdfNameObject(string data)
        {
            return CreateFromDecodedString(data);
        }

        /// <summary>
        /// Implicit conversion from <see cref="PdfNameObject"/> to <see cref="string"/>.
        /// </summary>
        public static implicit operator string(PdfNameObject data)
        {
            return data.ToString();
        }

        /// <summary>
        /// Convert object to name object
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfNameObject if the object can be converted, throws exception on failure</returns>
        public static PdfNameObject FromObject(PdfObject data)
        {
            return new PdfNameObject(data.ObjectHandle);
        }

        /// <summary>
        /// Try to convert object to name object, returning null if type doesn't match.
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfNameObject if the object is a name, null otherwise</returns>
        public static PdfNameObject TryFromObject(PdfObject data)
        {
            if (data.GetObjectType() != PdfObjectType.Name) {
                return null;
            }

            return new PdfNameObject(data.ObjectHandle);
        }

        #region IEquatable<PdfNameObject>

        /// <inheritdoc/>
        public bool Equals(PdfNameObject other)
        {
            if (other == null) {
                return false;
            }

            UInt32 result = NativeMethods.NameObject_Equals(Handle, other.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        #endregion

        #region object

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            if (obj is PdfNameObject) {
                return Equals(obj as PdfNameObject);
            }

            return base.Equals(obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return (int)GetHash();
        }

        #endregion

        /// <inheritdoc/>

        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }
    }
}
