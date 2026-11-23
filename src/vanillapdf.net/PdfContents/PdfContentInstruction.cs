using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfContents
{
    /// <summary>
    /// Base class for all content objects and operations.
    /// </summary>
    public class PdfContentInstruction : IDisposable
    {
        internal PdfContentInstructionSafeHandle InstructionHandle { get; }

        internal PdfContentInstruction(PdfContentInstructionSafeHandle handle)
        {
            InstructionHandle = handle;
        }

        /// <summary>
        /// Get derived type of current object
        /// </summary>
        /// <returns>Type of current content instruction on success, throws exception on failure</returns>
        public PdfContentInstructionType GetInstructionType()
        {
            UInt32 result = NativeMethods.ContentInstruction_GetInstructionType(InstructionHandle, out PdfContentInstructionType data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return EnumUtil<PdfContentInstructionType>.CheckedCast(data);
        }

        /// <inheritdoc/>

        public virtual void Dispose()
        {
            InstructionHandle?.Dispose();
        }
    }
}
