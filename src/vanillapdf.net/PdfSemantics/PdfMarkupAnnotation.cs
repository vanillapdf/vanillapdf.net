using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// Markup annotations are the annotation types used primarily to mark up the content of a document:
    /// text, free text, line, square, circle, polygon, polyline, highlight, underline, squiggly, strikeout,
    /// rubber stamp, caret, ink, file attachment, sound and redaction annotations.
    /// </summary>
    /// <remarks>
    /// They share the author, the dates, and the relationship to another annotation,
    /// which makes them a reply or a group.
    /// </remarks>
    public class PdfMarkupAnnotation : PdfAnnotation
    {
        internal PdfMarkupAnnotationSafeHandle MarkupHandle { get; }

        internal PdfMarkupAnnotation(PdfMarkupAnnotationSafeHandle handle) : base(handle)
        {
            MarkupHandle = handle;
        }

        // For the derived types, which convert to the base annotation only
        private protected PdfMarkupAnnotation(PdfAnnotationSafeHandle handle) : base(handle)
        {
            MarkupHandle = handle;
        }

        /// <summary>
        /// Create a markup annotation from a base annotation.
        /// </summary>
        /// <param name="annotation">The base annotation to convert.</param>
        /// <returns>A new <see cref="PdfMarkupAnnotation"/> instance.</returns>
        /// <exception cref="PdfParameterValueException">
        /// The annotation is not a markup annotation, for example a link, a popup or a widget.
        /// </exception>
        public static PdfMarkupAnnotation FromAnnotation(PdfAnnotation annotation)
        {
            UInt32 result = NativeMethods.MarkupAnnotation_FromBaseAnnotation(annotation.AnnotationHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return new PdfMarkupAnnotation(data);
        }

        /// <summary>
        /// Get or set the annotation author (T entry).
        /// Returns null if the annotation has no author.
        /// </summary>
        public PdfStringObject Author
        {
            get { return GetAuthor(); }
            set { SetAuthor(value); }
        }

        /// <summary>
        /// Get or set the date and time the annotation was last modified (M entry).
        /// Returns null if the annotation has no modification date.
        /// </summary>
        public PdfDate ModificationDate
        {
            get { return GetModificationDate(); }
            set { SetModificationDate(value); }
        }

        /// <summary>
        /// Get or set the date and time the annotation was created (CreationDate entry).
        /// Returns null if the annotation has no creation date.
        /// </summary>
        public PdfDate CreationDate
        {
            get { return GetCreationDate(); }
            set { SetCreationDate(value); }
        }

        /// <summary>
        /// Get or set the annotation this annotation refers to (IRT entry).
        /// Returns null if the annotation does not refer to another annotation.
        /// </summary>
        /// <remarks>
        /// The annotation is a reply to the other annotation, or is grouped with it, see <see cref="GetReplyType"/>.
        /// Both annotations have to be registered within the same document, for example with
        /// <see cref="PdfTextAnnotation.CreateFromDocument"/>.
        /// </remarks>
        /// <exception cref="PdfParameterValueException">
        /// One of the annotations is not registered within the document, or the annotation refers to itself.
        /// </exception>
        public PdfAnnotation InReplyTo
        {
            get { return GetInReplyTo(); }
            set { SetInReplyTo(value); }
        }

        /// <summary>
        /// Get the relationship to the annotation of <see cref="InReplyTo"/> (RT entry).
        /// </summary>
        /// <returns>
        /// The relationship, or null if the entry is not present. The PDF specification
        /// then defines the relationship as <see cref="PdfAnnotationReplyType.Reply"/>.
        /// </returns>
        public PdfAnnotationReplyType? GetReplyType()
        {
            UInt32 result = NativeMethods.MarkupAnnotation_GetReplyType(MarkupHandle, out PdfAnnotationReplyType data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return EnumUtil<PdfAnnotationReplyType>.CheckedCast(data);
        }

        /// <summary>
        /// Set the relationship to the annotation of <see cref="InReplyTo"/> (RT entry).
        /// </summary>
        /// <param name="value">The relationship to the other annotation.</param>
        public void SetReplyType(PdfAnnotationReplyType value)
        {
            UInt32 result = NativeMethods.MarkupAnnotation_SetReplyType(MarkupHandle, value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private PdfStringObject GetAuthor()
        {
            UInt32 result = NativeMethods.MarkupAnnotation_GetAuthor(MarkupHandle, out var data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfStringObject(data);
        }

        private void SetAuthor(PdfStringObject value)
        {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            UInt32 result = NativeMethods.MarkupAnnotation_SetAuthor(MarkupHandle, value.StringHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private PdfDate GetModificationDate()
        {
            UInt32 result = NativeMethods.MarkupAnnotation_GetModificationDate(MarkupHandle, out var data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDate(data);
        }

        private void SetModificationDate(PdfDate value)
        {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            UInt32 result = NativeMethods.MarkupAnnotation_SetModificationDate(MarkupHandle, value.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private PdfDate GetCreationDate()
        {
            UInt32 result = NativeMethods.MarkupAnnotation_GetCreationDate(MarkupHandle, out var data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDate(data);
        }

        private void SetCreationDate(PdfDate value)
        {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            UInt32 result = NativeMethods.MarkupAnnotation_SetCreationDate(MarkupHandle, value.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private PdfAnnotation GetInReplyTo()
        {
            UInt32 result = NativeMethods.MarkupAnnotation_GetInReplyTo(MarkupHandle, out var data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfAnnotation(data);
        }

        private void SetInReplyTo(PdfAnnotation value)
        {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            UInt32 result = NativeMethods.MarkupAnnotation_SetInReplyTo(MarkupHandle, value.AnnotationHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            base.Dispose();
            MarkupHandle?.Dispose();
        }
    }
}
