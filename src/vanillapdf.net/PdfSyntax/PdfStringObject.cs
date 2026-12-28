using System;
using System.Threading;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// Reprsents human readable text
    /// </summary>
    public class PdfStringObject : PdfObject
    {
        private PdfStringObjectSafeHandle _stringHandle;

        /// <summary>
        /// Handle to the object as a string object. A literal or hexadecimal string creates it
        /// from its own handle on first use, see <see cref="PdfObject.ObjectHandle"/>.
        /// </summary>
        internal PdfStringObjectSafeHandle StringHandle => Volatile.Read(ref _stringHandle) ?? InitializeStringHandle();

        internal PdfStringObject(PdfStringObjectSafeHandle handle)
        {
            _stringHandle = handle;
        }

        /// <summary>
        /// Constructor for derived types, which create the string handle on first use
        /// through <see cref="CreateStringHandle"/>.
        /// </summary>
        private protected PdfStringObject()
        {
        }

        /// <summary>
        /// Create the string handle from the typed handle of a derived type.
        /// </summary>
        private protected virtual PdfStringObjectSafeHandle CreateStringHandle()
        {
            throw new InvalidOperationException("The string object was created without a handle");
        }

        private protected override PdfObjectSafeHandle CreateObjectHandle() => StringHandle;

        // Same thread-safe lazy creation as PdfObject.ObjectHandle; see the comment there.
        private PdfStringObjectSafeHandle InitializeStringHandle()
        {
            var created = CreateStringHandle();

            // Another thread may have created it first; keep that one and release ours.
            var existing = Interlocked.CompareExchange(ref _stringHandle, created, null);
            if (existing != null) {
                created.Dispose();
                return existing;
            }

            return created;
        }

        /// <summary>
        /// Get value of underlying data buffer
        /// </summary>
        public PdfBuffer Value
        {
            get { return GetValue(); }
            set { SetValue(value); }
        }

        /// <summary>
        /// Value decoded as a PDF text string (PDF spec 7.9.2.2).
        /// The encoding is detected by the byte order mark: UTF-16BE, UTF-8 or PDFDocEncoding.
        /// </summary>
        /// <remarks>
        /// Use for strings that hold human readable text, such as document information
        /// entries, annotation contents or outline titles.
        /// A language escape sequence (PDF spec 7.9.2.2.1), an ESC-delimited language tag inside
        /// UTF-16BE or UTF-8 text, is not removed and is returned as part of the text.
        /// </remarks>
        public string TextValue
        {
            get { return GetTextValue(); }
        }

        /// <summary>
        /// Get derived type of current object
        /// </summary>
        /// <returns>Type of derived object on success, throws exception on failure</returns>
        public PdfStringType GetStringType()
        {
            UInt32 result = NativeMethods.StringObject_GetStringType(StringHandle, out PdfStringType data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return EnumUtil<PdfStringType>.CheckedCast(data);
        }

        private PdfBuffer GetValue()
        {
            UInt32 result = NativeMethods.StringObject_GetValue(StringHandle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(value);
        }

        private string GetTextValue()
        {
            using (var value = GetValue()) {
                return PdfTextStringEncoding.Decode(value.Data);
            }
        }

        private void SetValue(PdfBuffer value)
        {
            UInt32 result = NativeMethods.StringObject_SetValue(StringHandle, value.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Convert object to string object
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfStringObject if the object can be converted, throws exception on failure</returns>
        public static PdfStringObject FromObject(PdfObject data)
        {
            return new PdfStringObject(data.ObjectHandle);
        }

        /// <summary>
        /// Try to convert object to string object, returning null if type doesn't match.
        /// </summary>
        /// <param name="data">Handle to \ref PdfObject to be converted</param>
        /// <returns>A new instance of \ref PdfStringObject if the object is a string, null otherwise</returns>
        public static PdfStringObject TryFromObject(PdfObject data)
        {
            if (data.GetObjectType() != PdfObjectType.String) {
                return null;
            }
            return new PdfStringObject(data.ObjectHandle);
        }

        /// <inheritdoc/>

        public override void Dispose()
        {
            base.Dispose();

            // Only the handle that was created, if any
            Volatile.Read(ref _stringHandle)?.Dispose();
        }
    }
}
