using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// A link annotation represents a hypertext link to a destination
    /// elsewhere in the document or to an action to be performed.
    /// </summary>
    public class PdfLinkAnnotation : PdfAnnotation
    {
        internal PdfLinkAnnotationSafeHandle Handle { get; }

        internal PdfLinkAnnotation(PdfLinkAnnotationSafeHandle handle) : base(handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create a link annotation from a base annotation.
        /// </summary>
        /// <param name="annotation">The base annotation to convert.</param>
        /// <returns>A link annotation instance.</returns>
        public static PdfLinkAnnotation FromAnnotation(PdfAnnotation annotation)
        {
            UInt32 result = NativeMethods.LinkAnnotation_FromBaseAnnotation(annotation.AnnotationHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }
            return new PdfLinkAnnotation(data);
        }

        /// <summary>
        /// Get the destination associated with this link annotation.
        /// Returns null if no destination is specified (e.g. if the annotation uses an action instead).
        /// </summary>
        public PdfDestination Destination
        {
            get
            {
                UInt32 result = NativeMethods.LinkAnnotation_GetDestination(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }

                return new PdfDestination(data);
            }
        }

        /// <summary>
        /// Get the action associated with this link annotation.
        /// Returns null if no action is specified (e.g. if the annotation uses a destination instead).
        /// </summary>
        public PdfAction Action
        {
            get
            {
                UInt32 result = NativeMethods.LinkAnnotation_GetAction(Handle, out var data);
                if (result == PdfReturnValues.ERROR_OBJECT_MISSING) return null;
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }

                return new PdfAction(data);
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
