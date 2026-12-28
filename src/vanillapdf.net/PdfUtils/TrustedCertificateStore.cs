using System;
using vanillapdf.net.Interop;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfUtils
{
    /// <summary>
    /// Collection of trusted certificates for signature verification
    /// </summary>
    public class TrustedCertificateStore : IDisposable
    {
        internal TrustedCertificateStoreSafeHandle Handle { get; }

        internal TrustedCertificateStore(TrustedCertificateStoreSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Create an empty trusted certificate store
        /// </summary>
        /// <returns>New instance of TrustedCertificateStore</returns>
        public static TrustedCertificateStore Create()
        {
            UInt32 result = NativeMethods.TrustedCertificateStore_Create(out var handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new TrustedCertificateStore(handle);
        }

        /// <summary>
        /// Add a certificate from PEM format
        /// </summary>
        /// <param name="pemData">PEM-encoded certificate data</param>
        public void AddCertificateFromPEM(PdfBuffer pemData)
        {
            UInt32 result = NativeMethods.TrustedCertificateStore_AddCertificateFromPEM(Handle, pemData.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Add a certificate from DER format
        /// </summary>
        /// <param name="derData">DER-encoded certificate data</param>
        public void AddCertificateFromDER(PdfBuffer derData)
        {
            UInt32 result = NativeMethods.TrustedCertificateStore_AddCertificateFromDER(Handle, derData.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Add certificate revocation lists (CRL) from PEM format
        /// </summary>
        /// <remarks>
        /// All the CRLs in the data are added. When one of them is damaged, none is added.
        /// They are used only with <see cref="SignatureVerificationSettings.CheckRevocation"/>.
        /// </remarks>
        /// <param name="pemData">PEM-encoded CRL data</param>
        public void AddCrlFromPEM(PdfBuffer pemData)
        {
            if (pemData == null) {
                throw new ArgumentNullException(nameof(pemData));
            }

            UInt32 result = NativeMethods.TrustedCertificateStore_AddCrlFromPEM(Handle, pemData.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Add a certificate revocation list (CRL) from DER format
        /// </summary>
        /// <remarks>
        /// It is used only with <see cref="SignatureVerificationSettings.CheckRevocation"/>.
        /// </remarks>
        /// <param name="derData">DER-encoded CRL data</param>
        public void AddCrlFromDER(PdfBuffer derData)
        {
            if (derData == null) {
                throw new ArgumentNullException(nameof(derData));
            }

            UInt32 result = NativeMethods.TrustedCertificateStore_AddCrlFromDER(Handle, derData.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Load certificates from an OpenSSL hashed certificate directory (e.g., /etc/ssl/certs)
        /// </summary>
        /// <remarks>
        /// Only PEM files named by the subject hash (<c>&lt;hash&gt;.&lt;N&gt;</c>, and <c>&lt;hash&gt;.r&lt;N&gt;</c>
        /// for CRLs) are found, other files are ignored without an error.
        /// </remarks>
        /// <param name="directoryPath">Path to directory containing certificates</param>
        public void LoadFromDirectory(string directoryPath)
        {
            UInt32 result = NativeMethods.TrustedCertificateStore_LoadFromDirectory(Handle, directoryPath);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Load system default trusted certificates.
        /// On Windows: Uses Windows Certificate Store.
        /// On Linux/macOS: Uses OpenSSL default paths.
        /// </summary>
        public void LoadSystemDefaults()
        {
            UInt32 result = NativeMethods.TrustedCertificateStore_LoadSystemDefaults(Handle);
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
