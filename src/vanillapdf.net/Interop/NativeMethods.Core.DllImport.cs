#if NETSTANDARD2_0

using System;
using System.Runtime.InteropServices;
using vanillapdf.net.Utils;

namespace vanillapdf.net.Interop
{
    internal static partial class NativeMethods
    {
        #region Errors

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Errors_GetLastError(out UInt32 code);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Errors_GetPrintableErrorTextLength(UInt32 code, out UInt32 size);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Errors_GetPrintableErrorText(UInt32 code, byte[] buffer, UInt32 size);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Errors_GetLastErrorMessageLength(out UInt32 size);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Errors_GetLastErrorMessage(byte[] buffer, UInt32 size);

        #endregion

        #region LicenseInfo

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LicenseInfo_SetLicenseFile(
            [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaler))]
            string filename);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LicenseInfo_SetLicenseBuffer(PdfBufferSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LicenseInfo_IsValid([MarshalAs(UnmanagedType.I1)] out bool data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LicenseInfo_IsTemporary([MarshalAs(UnmanagedType.I1)] out bool data);

        #endregion

        #region LibraryInfo

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LibraryInfo_GetVersionMajor(out int data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LibraryInfo_GetVersionMinor(out int data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LibraryInfo_GetVersionPatch(out int data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LibraryInfo_GetVersionBuild(out int data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LibraryInfo_GetAuthor(out IntPtr data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LibraryInfo_GetBuildDay(out int data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LibraryInfo_GetBuildMonth(out int data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 LibraryInfo_GetBuildYear(out int data);

        #endregion

        #region Logging

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Logging_SetCallbackLogger(IntPtr sinkLog, IntPtr sinkFlush, IntPtr userdata);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Logging_SetRotatingFileLogger(
            [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaler))]
            string filename,
            int maxFileSize,
            int maxFiles);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Logging_Shutdown();

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention, CharSet = CharSet.Ansi)]
        public static extern UInt32 Logging_SetPattern(string pattern);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Logging_GetSeverity(out PdfUtils.PdfLoggingSeverity severity);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Logging_SetSeverity(PdfUtils.PdfLoggingSeverity severity);

        #endregion

        #region Buffer

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_Create(out PdfBufferSafeHandle handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_CreateFromData(IntPtr data, UIntPtr size, out PdfBufferSafeHandle handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_GetData(PdfBufferSafeHandle handle, out IntPtr data, out UIntPtr size);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_SetData(PdfBufferSafeHandle handle, IntPtr data, UIntPtr size);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_ToInputStream(PdfBufferSafeHandle handle, out PdfInputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_Equals(PdfBufferSafeHandle handle, PdfBufferSafeHandle other, [MarshalAs(UnmanagedType.I1)] out bool data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_Hash(PdfBufferSafeHandle handle, out UIntPtr data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_ToBase64(PdfBufferSafeHandle handle, out PdfBufferSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 Buffer_FromBase64(PdfBufferSafeHandle handle, out PdfBufferSafeHandle data);

        #endregion

        #region InputStream

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputStream_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention, CharSet = CharSet.Ansi)]
        public static extern UInt32 InputStream_CreateFromFile(string filename, out PdfInputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputStream_CreateFromBuffer(PdfBufferSafeHandle buffer, out PdfInputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputStream_ToBuffer(PdfInputStreamSafeHandle handle, out PdfBufferSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputStream_GetInputPosition(PdfInputStreamSafeHandle handle, out Int64 data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputStream_SetInputPosition(PdfInputStreamSafeHandle handle, Int64 data);

        #endregion

        #region OutputStream

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 OutputStream_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention, CharSet = CharSet.Ansi)]
        public static extern UInt32 OutputStream_CreateFromFile(string filename, out PdfOutputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 OutputStream_GetOutputPosition(PdfOutputStreamSafeHandle handle, out Int64 data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 OutputStream_SetOutputPosition(PdfOutputStreamSafeHandle handle, Int64 data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention, CharSet = CharSet.Ansi)]
        public static extern UInt32 OutputStream_WriteString(PdfOutputStreamSafeHandle handle, string data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 OutputStream_WriteBuffer(PdfOutputStreamSafeHandle handle, PdfBufferSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 OutputStream_Flush(PdfOutputStreamSafeHandle handle);

        #endregion

        #region InputOutputStream

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_ToInputStream(PdfInputOutputStreamSafeHandle handle, out PdfInputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_FromInputStream(PdfInputStreamSafeHandle handle, out PdfInputOutputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_ToOutputStream(PdfInputOutputStreamSafeHandle handle, out PdfOutputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_FromOutputStream(PdfOutputStreamSafeHandle handle, out PdfInputOutputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention, CharSet = CharSet.Ansi)]
        public static extern UInt32 InputOutputStream_CreateFromFile(string filename, out PdfInputOutputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_CreateFromMemory(out PdfInputOutputStreamSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_Read(PdfInputOutputStreamSafeHandle handle, Int64 length, IntPtr data, out Int64 readLength);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_ReadBuffer(PdfInputOutputStreamSafeHandle handle, Int64 length, out PdfBufferSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_GetInputPosition(PdfInputOutputStreamSafeHandle handle, out Int64 data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_SetInputPosition(PdfInputOutputStreamSafeHandle handle, Int64 data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_GetOutputPosition(PdfInputOutputStreamSafeHandle handle, out Int64 data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_SetOutputPosition(PdfInputOutputStreamSafeHandle handle, Int64 data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention, CharSet = CharSet.Ansi)]
        public static extern UInt32 InputOutputStream_WriteString(PdfInputOutputStreamSafeHandle handle, string data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_WriteBuffer(PdfInputOutputStreamSafeHandle handle, PdfBufferSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 InputOutputStream_Flush(PdfInputOutputStreamSafeHandle handle);

        #endregion

        #region SigningKey

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SigningKey_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SigningKey_CreateCustom(
            IntPtr initialize,
            IntPtr update,
            IntPtr final,
            IntPtr cleanup,
            IntPtr userdata,
            out PdfSigningKeySafeHandle data);

        #endregion

        #region ObjectDiagnostics

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 ObjectDiagnostics_GetActiveObjectCount(out Int64 result);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 ObjectDiagnostics_GetPeakObjectCount(out Int64 result);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 ObjectDiagnostics_GetTotalObjectsCreated(out Int64 result);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 ObjectDiagnostics_ResetCounters();

        #endregion

        #region PKCS12Key

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 PKCS12Key_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 PKCS12Key_ToSigningKey(PdfPKCS12KeySafeHandle handle, out PdfSigningKeySafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 PKCS12Key_FromSigningKey(PdfSigningKeySafeHandle handle, out PdfPKCS12KeySafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 PKCS12Key_CreateFromFile(
            [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaler))]
            string filename,
            [MarshalAs(UnmanagedType.LPStr)]
            string password,
            out PdfPKCS12KeySafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 PKCS12Key_CreateFromBuffer(
            PdfBufferSafeHandle buffer,
            [MarshalAs(UnmanagedType.LPStr)]
            string password,
            out PdfPKCS12KeySafeHandle data);

        #endregion

        #region TrustedCertificateStore

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TrustedCertificateStore_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TrustedCertificateStore_Create(out TrustedCertificateStoreSafeHandle handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TrustedCertificateStore_AddCertificateFromPEM(TrustedCertificateStoreSafeHandle handle, PdfBufferSafeHandle pemData);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TrustedCertificateStore_AddCertificateFromDER(TrustedCertificateStoreSafeHandle handle, PdfBufferSafeHandle derData);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TrustedCertificateStore_AddCrlFromPEM(TrustedCertificateStoreSafeHandle handle, PdfBufferSafeHandle pemData);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TrustedCertificateStore_AddCrlFromDER(TrustedCertificateStoreSafeHandle handle, PdfBufferSafeHandle derData);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TrustedCertificateStore_LoadFromDirectory(
            TrustedCertificateStoreSafeHandle handle,
            [MarshalAs(UnmanagedType.CustomMarshaler, MarshalTypeRef = typeof(Utf8StringMarshaler))]
            string directoryPath);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TrustedCertificateStore_LoadSystemDefaults(TrustedCertificateStoreSafeHandle handle);

        #endregion

        #region SignatureVerificationSettings

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_Create(out SignatureVerificationSettingsSafeHandle handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_GetSkipCertificateValidation(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] out bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_SetSkipCertificateValidation(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_GetCheckSigningTimeFlag(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] out bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_SetCheckSigningTimeFlag(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_GetAllowWeakAlgorithmsFlag(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] out bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_SetAllowWeakAlgorithmsFlag(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_GetCheckRevocationFlag(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] out bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_SetCheckRevocationFlag(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_GetAllowPartialChainFlag(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] out bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationSettings_SetAllowPartialChainFlag(SignatureVerificationSettingsSafeHandle handle, [MarshalAs(UnmanagedType.I1)] bool value);

        #endregion

        #region SignatureVerificationResult

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_GetStatus(SignatureVerificationResultSafeHandle handle, out PdfUtils.SignatureVerificationStatus status);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_GetMessage(SignatureVerificationResultSafeHandle handle, out PdfBufferSafeHandle buffer);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_IsSignatureValid(SignatureVerificationResultSafeHandle handle, [MarshalAs(UnmanagedType.I1)] out bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_IsDocumentIntact(SignatureVerificationResultSafeHandle handle, [MarshalAs(UnmanagedType.I1)] out bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_IsCertificateTrusted(SignatureVerificationResultSafeHandle handle, [MarshalAs(UnmanagedType.I1)] out bool value);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_GetSignerCertificate(SignatureVerificationResultSafeHandle handle, out PdfBufferSafeHandle buffer);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_GetCertificateChainCount(SignatureVerificationResultSafeHandle handle, out UIntPtr count);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_GetCertificateChainAt(SignatureVerificationResultSafeHandle handle, UIntPtr index, out PdfBufferSafeHandle buffer);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerificationResult_GetSignerCommonName(SignatureVerificationResultSafeHandle handle, out PdfBufferSafeHandle buffer);

        #endregion

        #region SignatureVerifier

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 SignatureVerifier_Verify(
            PdfBufferSafeHandle signedData,
            PdfBufferSafeHandle signatureContents,
            TrustedCertificateStoreSafeHandle trustedStore,
            SignatureVerificationSettingsSafeHandle settings,
            out SignatureVerificationResultSafeHandle result);

        #endregion

        #region TextStringEncoding

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TextStringEncoding_Detect(byte[] data, UIntPtr size, out PdfUtils.PdfTextStringEncodingType result);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 TextStringEncoding_PDFDocEncodingByteToUnicode(byte value, out UInt32 codepoint);

        #endregion

        #region CryptoSettings

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 CryptoSettings_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 CryptoSettings_Create(out PdfCryptoSettingsSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 CryptoSettings_GetLegacyAlgorithmsPolicy(PdfCryptoSettingsSafeHandle handle, out PdfUtils.PdfLegacyAlgorithmsPolicyType data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 CryptoSettings_SetLegacyAlgorithmsPolicy(PdfCryptoSettingsSafeHandle handle, Int32 value);

        #endregion

        #region CryptoUtils

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 CryptoUtils_Initialize(PdfCryptoSettingsSafeHandle settings);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 CryptoUtils_GetLegacyAlgorithmsAvailable([MarshalAs(UnmanagedType.I1)] out bool data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 CryptoUtils_Cleanup();

        #endregion

        #region MD5Digest

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 MD5Digest_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 MD5Digest_Create(out PdfMD5DigestSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 MD5Digest_Update(PdfMD5DigestSafeHandle handle, PdfBufferSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 MD5Digest_Final(PdfMD5DigestSafeHandle handle, out PdfBufferSafeHandle data);

        #endregion

        #region RC4Cipher

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 RC4Cipher_Release(IntPtr handle);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 RC4Cipher_CreateFromKey(PdfBufferSafeHandle key, out PdfRC4CipherSafeHandle data);

        [DllImport(LibraryName, CallingConvention = LibraryCallingConvention)]
        public static extern UInt32 RC4Cipher_Process(PdfRC4CipherSafeHandle handle, PdfBufferSafeHandle data, out PdfBufferSafeHandle result);

        #endregion
    }
}

#endif
