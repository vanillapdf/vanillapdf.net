using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// Cross-reference entry represents item within \ref PdfXref
    /// </summary>
    public class PdfXrefEntry : IDisposable
    {
        internal PdfXrefEntrySafeHandle BaseEntryHandle { get; }

        internal PdfXrefEntry(PdfXrefEntrySafeHandle handle)
        {
            BaseEntryHandle = handle;
        }

        /// <summary>
        /// Get derived type of current object
        /// </summary>
        /// <returns>Type of derived object on success, throws exception on failure</returns>
        public PdfXrefEntryType GetEntryType()
        {
            UInt32 result = NativeMethods.XrefEntry_GetType(BaseEntryHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return EnumUtil<PdfXrefEntryType>.CheckedCast(data);
        }

        /// <summary>
        /// Get indirect object's object number
        /// </summary>
        /// <returns>Object number this entry is referring to on success, throws exception on failure</returns>
        public UInt64 GetObjectNumber()
        {
            UInt32 result = NativeMethods.XrefEntry_GetObjectNumber(BaseEntryHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        /// <summary>
        /// Get indirect object's generation number
        /// </summary>
        /// <returns>Generation number this entry is referring to on success, throws exception on failure</returns>
        public UInt16 GetGenerationNumber()
        {
            UInt32 result = NativeMethods.XrefEntry_GetGenerationNumber(BaseEntryHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        /// <summary>
        /// Quick check, if the entry is used or compressed
        /// </summary>
        /// <returns>True if the entry type is used or compressed, false if the entry is free, throws exception on failure</returns>
        public bool InUse()
        {
            UInt32 result = NativeMethods.XrefEntry_InUse(BaseEntryHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        /// <inheritdoc/>

        public virtual void Dispose()
        {
            BaseEntryHandle?.Dispose();
        }
    }
}
