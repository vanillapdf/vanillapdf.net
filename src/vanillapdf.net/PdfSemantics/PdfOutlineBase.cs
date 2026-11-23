using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// Base class for document outlines
    /// </summary>
    public class PdfOutlineBase : IDisposable
    {
        internal PdfOutlineBaseSafeHandle OutlineBaseHandle { get; }

        internal PdfOutlineBase(PdfOutlineBaseSafeHandle handle)
        {
            OutlineBaseHandle = handle;
        }

        /// <summary>
        /// Get derived type of current object
        /// </summary>
        /// <returns>Type of derived object on success, throws exception on failure</returns>
        public PdfOutlineType GetOutlineType()
        {
            UInt32 result = NativeMethods.OutlineBase_GetOutlineType(OutlineBaseHandle, out PdfOutlineType data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return EnumUtil<PdfOutlineType>.CheckedCast(data);
        }

        /// <inheritdoc/>

        public virtual void Dispose()
        {
            OutlineBaseHandle?.Dispose();
        }
    }
}
