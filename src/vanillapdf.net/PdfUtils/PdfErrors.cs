using System;
using System.Diagnostics;
using System.Text;
using vanillapdf.net.Interop;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfUtils
{
    /// <summary>
    /// Class for obtaining error messages from native library
    /// </summary>
    public static class PdfErrors
    {
        /// <summary>
        /// Get last error code that occurred in the native library
        /// </summary>
        /// <returns>Error code of the last failed operation on success, throws exception if the error cannot be returned</returns>
        public static UInt32 GetLastError()
        {
            UInt32 result = NativeMethods.Errors_GetLastError(out UInt32 code);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw new PdfManagedException($"Could not get last error: {result}");
            }

            return code;
        }

        /// <summary>
        /// Get text representation of the error code
        /// </summary>
        /// <param name="error">Error code</param>
        /// <returns>Text representation of the error code on success, throws exception of failure</returns>
        public static string GetPrintableErrorText(UInt32 error)
        {
            UInt32 lengthResult = NativeMethods.Errors_GetPrintableErrorTextLength(error, out UInt32 length);
            if (lengthResult != PdfReturnValues.ERROR_SUCCESS) {
                throw new PdfManagedException($"Could not get last error message length: {lengthResult}");
            }

            int convertedLength = Convert.ToInt32(length);
            byte[] buffer = new byte[convertedLength];

            UInt32 messageResult = NativeMethods.Errors_GetPrintableErrorText(error, buffer, length);
            if (messageResult != PdfReturnValues.ERROR_SUCCESS) {
                throw new PdfManagedException($"Could not get last error message: {messageResult}");
            }

            // Find null terminator and create string
            int actualLength = Array.IndexOf(buffer, (byte)0);
            if (actualLength < 0) actualLength = convertedLength;
            return Encoding.ASCII.GetString(buffer, 0, actualLength);
        }

        /// <summary>
        /// Get additional text message of the last error
        /// </summary>
        /// <returns>Additional text message on success, throws exception on failure</returns>
        public static string GetLastErrorMessage()
        {
            UInt32 lengthResult = NativeMethods.Errors_GetLastErrorMessageLength(out UInt32 length);
            if (lengthResult != PdfReturnValues.ERROR_SUCCESS) {
                throw new PdfManagedException("Could not get last error message length");
            }

            int convertedLength = Convert.ToInt32(length);
            byte[] buffer = new byte[convertedLength];

            UInt32 messageResult = NativeMethods.Errors_GetLastErrorMessage(buffer, length);
            if (messageResult != PdfReturnValues.ERROR_SUCCESS) {
                throw new PdfManagedException("Could not get last error message");
            }

            // Find null terminator and create string
            int actualLength = Array.IndexOf(buffer, (byte)0);
            if (actualLength < 0) actualLength = convertedLength;
            return Encoding.ASCII.GetString(buffer, 0, actualLength);
        }

        /// <summary>
        /// Create an exception for a failed non-trivial native call.
        /// The exception type always follows the return code; the last error
        /// of the thread only provides the detailed message.
        /// </summary>
        /// <param name="result">Return code of the failed native call</param>
        internal static PdfUnmanagedException GetLastErrorException(uint result)
        {
            // Every failing non-trivial native call stores its own code as the last error
            Debug.Assert(GetLastError() == result, "Native call failed without storing its return code as the last error");

            string message = GetLastErrorMessage();
            return PdfUnmanagedException.GetException(result, message);
        }

        /// <summary>
        /// Create an exception from the return code alone.
        /// Use for trivial native calls (marked with SuppressGCTransition),
        /// which never set the last error of the thread.
        /// </summary>
        /// <param name="value">Return code of the failed native call</param>
        internal static PdfUnmanagedException GetErrorException(uint value)
        {
            string message = GetPrintableErrorText(value);
            return PdfUnmanagedException.GetException(value, message);
        }

    }
}
