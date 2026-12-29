using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// A highlight annotation appears as a highlight over a region of text in the document.
    /// When opened, it shall display a pop-up window containing the text of the associated note.
    /// </summary>
    public class PdfHighlightAnnotation : PdfMarkupAnnotation
    {
        internal PdfHighlightAnnotationSafeHandle Handle { get; }

        internal PdfHighlightAnnotation(PdfHighlightAnnotationSafeHandle handle) : base(handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create a new highlight annotation registered as an indirect object within the document.
        /// </summary>
        /// <remarks>
        /// The new annotation carries an empty rectangle; set it with <see cref="PdfAnnotation.Rect"/>.
        /// Add it to a page through <see cref="PdfPageAnnotations"/>.
        /// </remarks>
        /// <param name="document">The document that owns the new annotation.</param>
        /// <returns>A new <see cref="PdfHighlightAnnotation"/> instance.</returns>
        public static PdfHighlightAnnotation CreateFromDocument(PdfDocument document)
        {
            UInt32 result = NativeMethods.HighlightAnnotation_CreateFromDocument(document.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfHighlightAnnotation(data);
        }

        /// <summary>
        /// Create a new empty highlight annotation.
        /// </summary>
        [Obsolete("Creates an annotation that is not registered within a document, so other objects cannot refer to it. Use CreateFromDocument instead.")]
        public static PdfHighlightAnnotation Create()
        {
            UInt32 result = NativeMethods.HighlightAnnotation_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
            return new PdfHighlightAnnotation(data);
        }

        /// <summary>
        /// Create a new highlight annotation with the specified rectangle.
        /// </summary>
        /// <param name="rect">The bounding rectangle for the annotation.</param>
        [Obsolete("Creates an annotation that is not registered within a document, so other objects cannot refer to it. Use CreateFromDocument instead.")]
        public static PdfHighlightAnnotation CreateFromRect(PdfRectangle rect)
        {
            UInt32 result = NativeMethods.HighlightAnnotation_CreateFromRect(rect.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
            return new PdfHighlightAnnotation(data);
        }

        /// <summary>
        /// Create a highlight annotation from a base annotation.
        /// </summary>
        /// <param name="annotation">The base annotation to convert.</param>
        public static new PdfHighlightAnnotation FromAnnotation(PdfAnnotation annotation)
        {
            UInt32 result = NativeMethods.HighlightAnnotation_FromBaseAnnotation(annotation.AnnotationHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }
            return new PdfHighlightAnnotation(data);
        }

        /// <summary>
        /// Get or set the quad points array for text markup.
        /// </summary>
        public PdfArrayObject QuadPoints
        {
            get
            {
                UInt32 result = NativeMethods.HighlightAnnotation_GetQuadPoints(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfArrayObject(data);
            }
            set
            {
                UInt32 result = NativeMethods.HighlightAnnotation_SetQuadPoints(Handle, value.Handle);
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
