using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// A free text annotation displays text directly on the page.
    /// Unlike an ordinary text annotation, a free text annotation has no
    /// open or closed state; instead, the text shall always be visible.
    /// </summary>
    public class PdfFreeTextAnnotation : PdfAnnotation
    {
        internal PdfFreeTextAnnotationSafeHandle Handle { get; }

        internal PdfFreeTextAnnotation(PdfFreeTextAnnotationSafeHandle handle) : base(handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create a new free text annotation registered as an indirect object within the document.
        /// </summary>
        /// <remarks>
        /// The new annotation carries an empty rectangle; set it with <see cref="PdfAnnotation.Rect"/>.
        /// A free text annotation requires a default appearance, set it with <see cref="DefaultAppearanceString"/>,
        /// and the contents with <see cref="PdfAnnotation.ContentsString"/>.
        /// Add it to a page through <see cref="PdfPageAnnotations"/>.
        /// </remarks>
        /// <param name="document">The document that owns the new annotation.</param>
        /// <returns>A new <see cref="PdfFreeTextAnnotation"/> instance.</returns>
        public static PdfFreeTextAnnotation CreateFromDocument(PdfDocument document)
        {
            UInt32 result = NativeMethods.FreeTextAnnotation_CreateFromDocument(document.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfFreeTextAnnotation(data);
        }

        /// <summary>
        /// Create a new free text annotation.
        /// </summary>
        /// <param name="rect">The bounding rectangle for the annotation.</param>
        /// <param name="contents">The text contents of the annotation.</param>
        /// <param name="defaultAppearance">The default appearance string (font and size).</param>
        [Obsolete("Accepts only literal strings. Use CreateFromDocument and set ContentsString and DefaultAppearanceString instead.")]
        public static PdfFreeTextAnnotation Create(PdfRectangle rect, PdfLiteralStringObject contents, PdfLiteralStringObject defaultAppearance)
        {
            UInt32 result = NativeMethods.FreeTextAnnotation_Create(rect.Handle, contents.Handle, defaultAppearance.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
            return new PdfFreeTextAnnotation(data);
        }

        /// <summary>
        /// Create a free text annotation from a base annotation.
        /// </summary>
        /// <param name="annotation">The base annotation to convert.</param>
        public static PdfFreeTextAnnotation FromAnnotation(PdfAnnotation annotation)
        {
            UInt32 result = NativeMethods.FreeTextAnnotation_FromBaseAnnotation(annotation.AnnotationHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }
            return new PdfFreeTextAnnotation(data);
        }

        /// <summary>
        /// Get or set the default appearance string.
        /// Fails with <see cref="PdfConversionException"/> when the entry is stored as a hexadecimal string.
        /// </summary>
        [Obsolete("Fails on a default appearance stored as a hexadecimal string. Use DefaultAppearanceString instead.")]
        public PdfLiteralStringObject DefaultAppearance
        {
            get
            {
                UInt32 result = NativeMethods.FreeTextAnnotation_GetDefaultAppearance(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfLiteralStringObject(data);
            }
            set
            {
                UInt32 result = NativeMethods.FreeTextAnnotation_SetDefaultAppearance(Handle, value.Handle);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
            }
        }

        /// <summary>
        /// Get or set the default appearance string.
        /// The entry may be stored as a literal or a hexadecimal string.
        /// Returns null if the annotation has no default appearance.
        /// </summary>
        public PdfStringObject DefaultAppearanceString
        {
            get { return GetDefaultAppearanceString(); }
            set { SetDefaultAppearanceString(value); }
        }

        private PdfStringObject GetDefaultAppearanceString()
        {
            UInt32 result = NativeMethods.FreeTextAnnotation_GetDefaultAppearanceString(Handle, out var data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfStringObject(data);
        }

        private void SetDefaultAppearanceString(PdfStringObject value)
        {
            UInt32 result = NativeMethods.FreeTextAnnotation_SetDefaultAppearanceString(Handle, value.StringHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Get or set the annotation author.
        /// </summary>
        public PdfStringObject Author
        {
            get
            {
                UInt32 result = NativeMethods.FreeTextAnnotation_GetAuthor(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfStringObject(data);
            }
            set
            {
                UInt32 result = NativeMethods.FreeTextAnnotation_SetAuthor(Handle, value.StringHandle);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
            }
        }

        /// <summary>
        /// Get or set the annotation modification date.
        /// </summary>
        public PdfDate ModificationDate
        {
            get
            {
                UInt32 result = NativeMethods.FreeTextAnnotation_GetModificationDate(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfDate(data);
            }
            set
            {
                UInt32 result = NativeMethods.FreeTextAnnotation_SetModificationDate(Handle, value.Handle);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
            }
        }

        /// <summary>
        /// Get or set the annotation creation date.
        /// </summary>
        public PdfDate CreationDate
        {
            get
            {
                UInt32 result = NativeMethods.FreeTextAnnotation_GetCreationDate(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfDate(data);
            }
            set
            {
                UInt32 result = NativeMethods.FreeTextAnnotation_SetCreationDate(Handle, value.Handle);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
            }
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            base.Dispose();
            Handle?.Dispose();
        }
    }
}
