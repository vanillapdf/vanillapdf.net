using System;
using System.Text;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// Represents low-level interface for manipulating file structure
    /// </summary>
    public class PdfFile : IDisposable
    {
        internal PdfFileSafeHandle Handle { get; }

        internal PdfFile(PdfFileSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Get version of PDF standard the document is conforming to
        /// </summary>
        public PdfVersion Version
        {
            get { return GetVersion(); }
        }

        /// <summary>
        /// Get the name of the current file on the physical filesystem
        /// </summary>
        public string Filename
        {
            get { return GetFilename(); }
        }

        /// <summary>
        /// Determines if the file is encrypted
        /// </summary>
        public bool Encrypted
        {
            get { return IsEncrypted(); }
        }

        /// <summary>
        /// Determines if the cross-reference data could not be read and was rebuilt by scanning the whole file.
        /// Such a file cannot be saved as an incremental update.
        /// Returns false before <see cref="Initialize"/>.
        /// </summary>
        public bool Recovered
        {
            get { return IsRecovered(); }
        }

        /// <summary>
        /// The access granted by unlocking the encrypted file.
        /// </summary>
        /// <remarks>
        /// The owner password is checked first, so a password that is both the owner and the user password
        /// gives <see cref="PdfEncryptionAccessType.Owner"/>. The access is only ever raised: unlocking with
        /// the user password after the owner password keeps the owner access.
        /// </remarks>
        public PdfEncryptionAccessType EncryptionAccess
        {
            get { return GetEncryptionAccess(); }
        }

        /// <summary>
        /// Cross-reference chain contains list of all indirect objects
        /// </summary>
        public PdfXrefChain XrefChain
        {
            get { return GetXrefChain(); }
        }

        /// <summary>
        /// Opens an existing file from the specified location
        /// </summary>
        /// <param name="filename">path to existing file location</param>
        /// <returns>A new \ref PdfFile instance on success, throws exception on failure</returns>
        public static PdfFile Open(string filename)
        {
            UInt32 result = NativeMethods.File_Open(filename, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfFile(data);
        }

        /// <summary>
        /// Opens an existing file from the specified location using the given I/O strategy
        /// </summary>
        /// <param name="filename">path to existing file location</param>
        /// <param name="strategy">I/O backend strategy to use</param>
        /// <returns>A new \ref PdfFile instance on success, throws exception on failure</returns>
        public static PdfFile Open(string filename, IOStrategyType strategy)
        {
            UInt32 result = NativeMethods.File_OpenWithStrategy(filename, strategy, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfFile(data);
        }

        /// <summary>
        /// Open file from existing \ref PdfUtils.PdfInputOutputStream containing a valid PDF document structure
        /// </summary>
        /// <param name="stream">Stream containing a valid PDF document structure</param>
        /// <param name="name">Filename for logging purposes</param>
        /// <returns>A new \ref PdfFile instance on success, throws exception on failure</returns>
        public static PdfFile OpenStream(PdfInputOutputStream stream, string name)
        {
            UInt32 result = NativeMethods.File_OpenStream(stream.Handle, name, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfFile(data);
        }

        /// <summary>
        /// Creates a file for writing.
        /// Truncates the contents if it already exists.
        /// </summary>
        /// <param name="filename"></param>
        /// <returns></returns>
        public static PdfFile Create(string filename)
        {
            UInt32 result = NativeMethods.File_Create(filename, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfFile(data);
        }

        /// <summary>
        /// Creates a file for writing using the given I/O strategy.
        /// Truncates the contents if it already exists.
        /// </summary>
        /// <param name="filename">path to file location</param>
        /// <param name="strategy">I/O backend strategy to use</param>
        /// <returns>A new \ref PdfFile instance on success, throws exception on failure</returns>
        public static PdfFile Create(string filename, IOStrategyType strategy)
        {
            UInt32 result = NativeMethods.File_CreateWithStrategy(filename, strategy, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfFile(data);
        }

        /// <summary>
        /// Creates a new file content in the specified \ref PdfUtils.PdfInputOutputStream
        /// </summary>
        /// <param name="stream">Stream to receive data when the file is saved</param>
        /// <param name="name">Filename for logging purposes</param>
        /// <returns>A new \ref PdfFile instance on success, throws exception on failure</returns>
        public static PdfFile CreateStream(PdfInputOutputStream stream, string name)
        {
            UInt32 result = NativeMethods.File_CreateStream(stream.Handle, name, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfFile(data);
        }

        /// <summary>
        /// Reads the file cross-reference tables and initialized basic properties
        /// </summary>
        public void Initialize()
        {
            UInt32 result = NativeMethods.File_Initialize(Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        private PdfVersion GetVersion()
        {
            UInt32 result = NativeMethods.File_GetVersion(Handle, out PdfVersion data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return EnumUtil<PdfVersion>.CheckedCast(data);
        }

        private string GetFilename()
        {
            UInt32 result = NativeMethods.File_GetFilename(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            using (var buffer = new PdfBuffer(data)) {
                return Encoding.UTF8.GetString(buffer.Data);
            }
        }

        private bool IsEncrypted()
        {
            UInt32 result = NativeMethods.File_IsEncrypted(Handle, out bool data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private bool IsRecovered()
        {
            UInt32 result = NativeMethods.File_IsRecovered(Handle, out bool data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private PdfEncryptionAccessType GetEncryptionAccess()
        {
            UInt32 result = NativeMethods.File_GetEncryptionAccess(Handle, out PdfEncryptionAccessType data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return EnumUtil<PdfEncryptionAccessType>.CheckedCast(data);
        }

        /// <summary>
        /// Get the user access permissions of the encrypted file as the bits stored in the file,
        /// including the reserved ones. The value is usually negative.
        /// </summary>
        /// <remarks>
        /// A set bit grants its action. The permissions apply when <see cref="EncryptionAccess"/> is
        /// <see cref="PdfEncryptionAccessType.User"/>. For the permissions as flags use
        /// \ref PdfSemantics.PdfDocument.GetUserAccessPermissions.
        /// </remarks>
        /// <returns>Permission bits on success, throws exception on failure</returns>
        /// <exception cref="PdfInvalidOperationException">The file is not encrypted.</exception>
        public Int32 GetUserAccessPermissions()
        {
            UInt32 result = NativeMethods.File_GetUserAccessPermissions(Handle, out Int32 data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        /// <summary>
        /// Set encryption password for files that require authentication
        /// </summary>
        /// <param name="password">Clear-text password to be used to decrypt the file</param>
        /// <returns>true if the password is correct, false if incorrect, throw exception on failure</returns>
        public bool SetEncryptionPassword(string password)
        {
            UInt32 result = NativeMethods.File_SetEncryptionPassword(Handle, password);
            if (result == PdfReturnValues.ERROR_INVALID_PASSWORD) {
                return false;
            }

            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return true;
        }

        /// <summary>
        /// Allocate a new cross reference table entry for the file.
        /// </summary>
        /// <returns>The newly allocated <see cref="PdfXrefUsedEntry"/>.</returns>
        public PdfXrefUsedEntry AllocateNewEntry()
        {
            UInt32 result = NativeMethods.File_AllocateNewEntry(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return new PdfXrefUsedEntry(data);
        }

        private PdfXrefChain GetXrefChain()
        {
            UInt32 result = NativeMethods.File_XrefChain(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfXrefChain(data);
        }

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>A string that represents the current object.</returns>
        public override string ToString()
        {
            return Filename;
        }

        /// <inheritdoc/>

        public void Dispose()
        {
            Handle?.Dispose();
        }
    }
}
