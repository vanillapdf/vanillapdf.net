using System;
using vanillapdf.net.Interop;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfUtils
{
    /// <summary>
    /// Configuration settings for signature verification
    /// </summary>
    public class SignatureVerificationSettings : IDisposable
    {
        internal SignatureVerificationSettingsSafeHandle Handle { get; }

        internal SignatureVerificationSettings(SignatureVerificationSettingsSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create new signature verification settings with default values
        /// </summary>
        /// <returns>New instance of SignatureVerificationSettings</returns>
        public static SignatureVerificationSettings Create()
        {
            UInt32 result = NativeMethods.SignatureVerificationSettings_Create(out var handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new SignatureVerificationSettings(handle);
        }

        /// <summary>
        /// Gets or sets whether to skip certificate validation.
        /// When enabled, signature verification will skip X509 certificate chain validation.
        /// The cryptographic signature is still verified, but the certificate chain is not
        /// validated against the trust store.
        /// </summary>
        /// <remarks>
        /// This is a security bypass intended for testing/debugging only.
        /// In production, certificates should be properly added to the trust store.
        /// </remarks>
        public bool SkipCertificateValidation
        {
            get
            {
                UInt32 result = NativeMethods.SignatureVerificationSettings_GetSkipCertificateValidation(Handle, out var value);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return value;
            }
            set
            {
                UInt32 result = NativeMethods.SignatureVerificationSettings_SetSkipCertificateValidation(Handle, value);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to validate certificate chain at signing time instead of current time
        /// </summary>
        public bool CheckSigningTime
        {
            get
            {
                UInt32 result = NativeMethods.SignatureVerificationSettings_GetCheckSigningTimeFlag(Handle, out var value);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return value;
            }
            set
            {
                UInt32 result = NativeMethods.SignatureVerificationSettings_SetCheckSigningTimeFlag(Handle, value);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to allow weak algorithms (MD5, SHA-1, RSA less than 2048 bits)
        /// </summary>
        public bool AllowWeakAlgorithms
        {
            get
            {
                UInt32 result = NativeMethods.SignatureVerificationSettings_GetAllowWeakAlgorithmsFlag(Handle, out var value);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
                return value;
            }
            set
            {
                UInt32 result = NativeMethods.SignatureVerificationSettings_SetAllowWeakAlgorithmsFlag(Handle, value);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }
            }
        }

        /// <summary>
        /// Gets or sets whether to check every certificate of the chain against the CRLs of the trust store.
        /// The default is false.
        /// </summary>
        /// <remarks>
        /// Nothing is downloaded, and the revocation data embedded in the document is not read. A certificate
        /// without a usable CRL gives <see cref="SignatureVerificationStatus.RevocationUnknown"/>.
        /// Has no effect with <see cref="SkipCertificateValidation"/>.
        /// </remarks>
        public bool CheckRevocation
        {
            get { return GetCheckRevocation(); }
            set { SetCheckRevocation(value); }
        }

        /// <summary>
        /// Gets or sets whether the chain can end at any certificate of the trust store.
        /// By default it must end at a self-signed root.
        /// </summary>
        /// <remarks>
        /// When enabled, every certificate in the trust store is a trust anchor.
        /// Add only certificates that are trusted as issuers.
        /// </remarks>
        public bool AllowPartialChain
        {
            get { return GetAllowPartialChain(); }
            set { SetAllowPartialChain(value); }
        }

        private bool GetCheckRevocation()
        {
            UInt32 result = NativeMethods.SignatureVerificationSettings_GetCheckRevocationFlag(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return value;
        }

        private void SetCheckRevocation(bool value)
        {
            UInt32 result = NativeMethods.SignatureVerificationSettings_SetCheckRevocationFlag(Handle, value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private bool GetAllowPartialChain()
        {
            UInt32 result = NativeMethods.SignatureVerificationSettings_GetAllowPartialChainFlag(Handle, out var value);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return value;
        }

        private void SetAllowPartialChain(bool value)
        {
            UInt32 result = NativeMethods.SignatureVerificationSettings_SetAllowPartialChainFlag(Handle, value);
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
