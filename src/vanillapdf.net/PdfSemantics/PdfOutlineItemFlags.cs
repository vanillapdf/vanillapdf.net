using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// Style characteristics for displaying an outline item's text (/F entry).
    /// </summary>
    public class PdfOutlineItemFlags : IDisposable
    {
        internal PdfOutlineItemFlagsSafeHandle Handle { get; }

        internal PdfOutlineItemFlags(PdfOutlineItemFlagsSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// If true, the outline item shall be displayed in italic.
        /// </summary>
        public bool IsItalic
        {
            get => GetIsItalic();
        }

        /// <summary>
        /// If true, the outline item shall be displayed in bold.
        /// </summary>
        public bool IsBold
        {
            get => GetIsBold();
        }

        private bool GetIsItalic()
        {
            UInt32 result = NativeMethods.OutlineItemFlags_IsItalic(Handle, out bool data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private bool GetIsBold()
        {
            UInt32 result = NativeMethods.OutlineItemFlags_IsBold(Handle, out bool data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            Handle?.Dispose();
        }
    }
}
