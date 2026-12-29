using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// A text annotation represents a "sticky note" attached to a point in the PDF document.
    /// When closed, the annotation shall appear as an icon; when open, it shall display
    /// a pop-up window containing the text of the note.
    /// </summary>
    public class PdfTextAnnotation : PdfAnnotation
    {
        internal PdfTextAnnotationSafeHandle Handle { get; }

        internal PdfTextAnnotation(PdfTextAnnotationSafeHandle handle) : base(handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create a new text annotation registered as an indirect object within the document.
        /// </summary>
        /// <remarks>
        /// The new annotation carries an empty rectangle; set it with <see cref="PdfAnnotation.Rect"/>.
        /// Set the contents with <see cref="PdfAnnotation.ContentsText"/>.
        /// Add it to a page through <see cref="PdfPageAnnotations"/>.
        /// </remarks>
        /// <param name="document">The document that owns the new annotation.</param>
        /// <returns>A new <see cref="PdfTextAnnotation"/> instance.</returns>
        public static PdfTextAnnotation CreateFromDocument(PdfDocument document)
        {
            UInt32 result = NativeMethods.TextAnnotation_CreateFromDocument(document.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfTextAnnotation(data);
        }

        /// <summary>
        /// Create a new text annotation with the specified rectangle.
        /// </summary>
        /// <param name="rect">The bounding rectangle for the annotation.</param>
        public static PdfTextAnnotation Create(PdfRectangle rect)
        {
            UInt32 result = NativeMethods.TextAnnotation_Create(rect.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
            return new PdfTextAnnotation(data);
        }

        /// <summary>
        /// Create a new text annotation with the specified rectangle and contents.
        /// </summary>
        /// <param name="rect">The bounding rectangle for the annotation.</param>
        /// <param name="contents">The text contents of the annotation.</param>
        [Obsolete("Accepts only a literal string. Use CreateFromDocument and set ContentsString instead.")]
        public static PdfTextAnnotation CreateWithContents(PdfRectangle rect, PdfLiteralStringObject contents)
        {
            UInt32 result = NativeMethods.TextAnnotation_CreateWithContents(rect.Handle, contents.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
            return new PdfTextAnnotation(data);
        }

        /// <summary>
        /// Create a text annotation from a base annotation.
        /// </summary>
        /// <param name="annotation">The base annotation to convert.</param>
        public static PdfTextAnnotation FromAnnotation(PdfAnnotation annotation)
        {
            UInt32 result = NativeMethods.TextAnnotation_FromBaseAnnotation(annotation.AnnotationHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }
            return new PdfTextAnnotation(data);
        }

        /// <summary>
        /// Get or set the annotation author.
        /// </summary>
        public PdfStringObject Author
        {
            get
            {
                UInt32 result = NativeMethods.TextAnnotation_GetAuthor(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfStringObject(data);
            }
            set
            {
                UInt32 result = NativeMethods.TextAnnotation_SetAuthor(Handle, value.StringHandle);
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
                UInt32 result = NativeMethods.TextAnnotation_GetModificationDate(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfDate(data);
            }
            set
            {
                UInt32 result = NativeMethods.TextAnnotation_SetModificationDate(Handle, value.Handle);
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
                UInt32 result = NativeMethods.TextAnnotation_GetCreationDate(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfDate(data);
            }
            set
            {
                UInt32 result = NativeMethods.TextAnnotation_SetCreationDate(Handle, value.Handle);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
            }
        }

        /// <summary>
        /// Get or set the state of the annotation (State entry).
        /// Returns null if the annotation has no state.
        /// </summary>
        /// <remarks>
        /// A text annotation that is a reply to another annotation (IRT entry) can carry a state
        /// of the annotation it refers to. The state belongs to a <see cref="StateModel"/>, so set both:
        /// <c>Marked</c> and <c>Unmarked</c> in the <c>Marked</c> model, <c>Accepted</c>, <c>Rejected</c>,
        /// <c>Cancelled</c>, <c>Completed</c> and <c>None</c> in the <c>Review</c> model.
        /// </remarks>
        public PdfStringObject State
        {
            get { return GetState(); }
            set { SetState(value); }
        }

        /// <summary>
        /// Get or set the state model <see cref="State"/> belongs to (StateModel entry).
        /// The PDF specification defines the models <c>Marked</c> and <c>Review</c>.
        /// Returns null if the annotation has no state model.
        /// </summary>
        public PdfStringObject StateModel
        {
            get { return GetStateModel(); }
            set { SetStateModel(value); }
        }

        private PdfStringObject GetState()
        {
            UInt32 result = NativeMethods.TextAnnotation_GetState(Handle, out var data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfStringObject(data);
        }

        private void SetState(PdfStringObject value)
        {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            UInt32 result = NativeMethods.TextAnnotation_SetState(Handle, value.StringHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private PdfStringObject GetStateModel()
        {
            UInt32 result = NativeMethods.TextAnnotation_GetStateModel(Handle, out var data);
            if (result == PdfReturnValues.ERROR_OBJECT_MISSING) {
                return null;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfStringObject(data);
        }

        private void SetStateModel(PdfStringObject value)
        {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            UInt32 result = NativeMethods.TextAnnotation_SetStateModel(Handle, value.StringHandle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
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
