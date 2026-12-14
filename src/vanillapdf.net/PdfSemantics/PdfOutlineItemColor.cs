using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// Color used for an outline item's text (/C entry), in the DeviceRGB color space.
    /// Each component is a number in the range 0.0 to 1.0.
    /// </summary>
    public class PdfOutlineItemColor : IDisposable
    {
        internal PdfOutlineItemColorSafeHandle Handle { get; }

        internal PdfOutlineItemColor(PdfOutlineItemColorSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// The red component of the color.
        /// </summary>
        public double Red
        {
            get => GetRed();
            set => SetRed(value);
        }

        /// <summary>
        /// The green component of the color.
        /// </summary>
        public double Green
        {
            get => GetGreen();
            set => SetGreen(value);
        }

        /// <summary>
        /// The blue component of the color.
        /// </summary>
        public double Blue
        {
            get => GetBlue();
            set => SetBlue(value);
        }

        private double GetRed()
        {
            UInt32 result = NativeMethods.OutlineItemColor_GetRedValue(Handle, out double data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private void SetRed(double value)
        {
            UInt32 result = NativeMethods.OutlineItemColor_SetRedValue(Handle, value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private double GetGreen()
        {
            UInt32 result = NativeMethods.OutlineItemColor_GetGreenValue(Handle, out double data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private void SetGreen(double value)
        {
            UInt32 result = NativeMethods.OutlineItemColor_SetGreenValue(Handle, value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private double GetBlue()
        {
            UInt32 result = NativeMethods.OutlineItemColor_GetBlueValue(Handle, out double data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private void SetBlue(double value)
        {
            UInt32 result = NativeMethods.OutlineItemColor_SetBlueValue(Handle, value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            Handle?.Dispose();
        }
    }
}
