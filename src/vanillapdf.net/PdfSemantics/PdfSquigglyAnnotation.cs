using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// A squiggly annotation appears as a jagged underline beneath text in the document.
    /// When opened, it shall display a pop-up window containing the text of the associated note.
    /// </summary>
    public class PdfSquigglyAnnotation : PdfMarkupAnnotation
    {
        internal PdfSquigglyAnnotationSafeHandle Handle { get; }

        internal PdfSquigglyAnnotation(PdfSquigglyAnnotationSafeHandle handle) : base(handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create a new squiggly annotation registered as an indirect object within the document.
        /// </summary>
        /// <remarks>
        /// The new annotation carries an empty rectangle; set it with <see cref="PdfAnnotation.Rect"/>.
        /// Add it to a page through <see cref="PdfPageAnnotations"/>.
        /// </remarks>
        /// <param name="document">The document that owns the new annotation.</param>
        /// <returns>A new <see cref="PdfSquigglyAnnotation"/> instance.</returns>
        public static PdfSquigglyAnnotation CreateFromDocument(PdfDocument document)
        {
            UInt32 result = NativeMethods.SquigglyAnnotation_CreateFromDocument(document.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfSquigglyAnnotation(data);
        }

        /// <summary>
        /// Create a new empty squiggly annotation.
        /// </summary>
        [Obsolete("Creates an annotation that is not registered within a document, so other objects cannot refer to it. Use CreateFromDocument instead.")]
        public static PdfSquigglyAnnotation Create()
        {
            UInt32 result = NativeMethods.SquigglyAnnotation_Create(out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
            return new PdfSquigglyAnnotation(data);
        }

        /// <summary>
        /// Create a new squiggly annotation with the specified rectangle.
        /// </summary>
        /// <param name="rect">The bounding rectangle for the annotation.</param>
        [Obsolete("Creates an annotation that is not registered within a document, so other objects cannot refer to it. Use CreateFromDocument instead.")]
        public static PdfSquigglyAnnotation CreateFromRect(PdfRectangle rect)
        {
            UInt32 result = NativeMethods.SquigglyAnnotation_CreateFromRect(rect.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
            return new PdfSquigglyAnnotation(data);
        }

        /// <summary>
        /// Create a squiggly annotation from a base annotation.
        /// </summary>
        /// <param name="annotation">The base annotation to convert.</param>
        public static new PdfSquigglyAnnotation FromAnnotation(PdfAnnotation annotation)
        {
            UInt32 result = NativeMethods.SquigglyAnnotation_FromBaseAnnotation(annotation.AnnotationHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }
            return new PdfSquigglyAnnotation(data);
        }

        /// <summary>
        /// Get or set the quad points array for text markup.
        /// </summary>
        public PdfArrayObject QuadPoints
        {
            get
            {
                UInt32 result = NativeMethods.SquigglyAnnotation_GetQuadPoints(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return new PdfArrayObject(data);
            }
            set
            {
                UInt32 result = NativeMethods.SquigglyAnnotation_SetQuadPoints(Handle, value.Handle);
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
