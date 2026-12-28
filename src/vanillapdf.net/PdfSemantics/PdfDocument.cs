using System;
using System.Text;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// High-level counterpart of the \ref PdfSyntax.PdfFile
    /// </summary>
    public class PdfDocument : IDisposable
    {
        internal PdfDocumentSafeHandle Handle { get; }

        internal PdfDocument(PdfDocumentSafeHandle handle)
        {
            Handle = handle;
        }

        /// <summary>
        /// Open an existing document for reading and manipulation
        /// </summary>
        /// <param name="filename">path to existing document</param>
        /// <returns>A new \ref PdfDocument instance on success, throws exception on failure</returns>
        public static PdfDocument Open(string filename)
        {
            UInt32 result = NativeMethods.Document_Open(filename, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDocument(data);
        }

        /// <summary>
        /// Open an existing document for reading and manipulation using the given I/O strategy
        /// </summary>
        /// <param name="filename">path to existing document</param>
        /// <param name="strategy">I/O backend strategy to use</param>
        /// <returns>A new \ref PdfDocument instance on success, throws exception on failure</returns>
        public static PdfDocument Open(string filename, IOStrategyType strategy)
        {
            UInt32 result = NativeMethods.Document_OpenWithStrategy(filename, strategy, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDocument(data);
        }

        /// <summary>
        /// Open an existing document for reading and manipulation
        /// </summary>
        /// <param name="file">Handle to \ref PdfFile instance</param>
        /// <returns>A new \ref PdfDocument instance on success, throws exception on failure</returns>
        public static PdfDocument OpenFile(PdfFile file)
        {
            UInt32 result = NativeMethods.Document_OpenFile(file.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDocument(data);
        }

        /// <summary>
        /// Creates a new document at the specified location
        /// </summary>
        /// <param name="filename">path file to be created</param>
        /// <returns>A new \ref PdfDocument instance on success, throws exception on failure</returns>
        public static PdfDocument Create(string filename)
        {
            UInt32 result = NativeMethods.Document_Create(filename, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDocument(data);
        }

        /// <summary>
        /// Creates a new document at the specified location using the given I/O strategy
        /// </summary>
        /// <param name="filename">path file to be created</param>
        /// <param name="strategy">I/O backend strategy to use</param>
        /// <returns>A new \ref PdfDocument instance on success, throws exception on failure</returns>
        public static PdfDocument Create(string filename, IOStrategyType strategy)
        {
            UInt32 result = NativeMethods.Document_CreateWithStrategy(filename, strategy, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDocument(data);
        }

        /// <summary>
        /// Creates a new document at the specified location
        /// </summary>
        /// <param name="file">Handle to \ref PdfFile instance</param>
        /// <returns>A new \ref PdfDocument instance on success, throws exception on failure</returns>
        public static PdfDocument CreateFile(PdfFile file)
        {
            UInt32 result = NativeMethods.Document_CreateFile(file.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDocument(data);
        }

        /// <summary>
        /// Appends all pages from the specified document to the current instance
        /// </summary>
        /// <param name="source">Source document from which all pages will be extracted</param>
        public void AppendDocument(PdfDocument source)
        {
            UInt32 result = NativeMethods.Document_AppendDocument(Handle, source.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Get catalog entry (the root of all nested items) from the current document
        /// </summary>
        /// <returns>Handle to existing \ref PdfCatalog instance on success, throws exception on failure</returns>
        public PdfCatalog GetCatalog()
        {
            UInt32 result = NativeMethods.Document_GetCatalog(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfCatalog(data);
        }

        /// <summary>
        /// Saves current document at the specified location
        /// </summary>
        /// <param name="filename">file path where the document should be saved</param>
        public void Save(string filename)
        {
            UInt32 result = NativeMethods.Document_Save(Handle, filename);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Saves current document at the specified location
        /// </summary>
        /// <param name="destination">File handle to the destination path</param>
        public void SaveFile(PdfFile destination)
        {
            UInt32 result = NativeMethods.Document_SaveFile(Handle, destination.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Saves current document as an incremental update at the specified location.
        /// The original file content is preserved byte for byte, and only the modified objects
        /// are appended in a new section, so existing signatures stay intact.
        /// </summary>
        /// <param name="filename">Path to the destination file</param>
        public void SaveIncremental(string filename)
        {
            UInt32 result = NativeMethods.Document_SaveIncremental(Handle, filename);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Saves current document as an incremental update to the specified file.
        /// The original file content is preserved byte for byte, and only the modified objects
        /// are appended in a new section, so existing signatures stay intact.
        /// </summary>
        /// <param name="destination">File handle to the destination path</param>
        public void SaveIncrementalFile(PdfFile destination)
        {
            UInt32 result = NativeMethods.Document_SaveIncrementalFile(Handle, destination.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Sign current document using specified settings
        /// </summary>
        /// <remarks>
        /// A document opened from a file is signed as an incremental update, so the signatures it already
        /// carries stay valid. A new document, a recovered file (<see cref="PdfFile.Recovered"/>) and
        /// a document whose encryption was changed are written whole.
        /// </remarks>
        /// <param name="destination">Destination of the signed file</param>
        /// <param name="settings">Signature settings</param>
        /// <exception cref="PdfNotSupportedException">
        /// The document is written whole and already carries a signature, or its certification permits no changes.
        /// </exception>
        public void Sign(PdfFile destination, PdfDocumentSignatureSettings settings)
        {
            UInt32 result = NativeMethods.Document_Sign(Handle, destination.Handle, settings.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Sign current document into a signature field that already exists within it,
        /// which is how a signature gets a visible appearance.
        /// </summary>
        /// <remarks>
        /// <see cref="Sign"/> creates an invisible field of its own. This signs into one the caller
        /// has built and attached, see <see cref="PdfSignatureField.CreateFromDocument"/>.
        /// The document is written the same way as by <see cref="Sign"/>, so signatures in other fields stay valid.
        /// A failed attempt leaves the unfinished signature in the field - open the source again to retry.
        /// </remarks>
        /// <param name="destination">Destination of the signed file</param>
        /// <param name="qualifiedName">Fully qualified name of the signature field, as <see cref="PdfField.GetQualifiedName"/> produces it</param>
        /// <param name="settings">Signature settings</param>
        /// <exception cref="PdfParameterValueException">The field is not a signature field, or it is signed already.</exception>
        /// <exception cref="PdfNotSupportedException">
        /// The document is written whole and already carries a signature, or its certification permits no changes.
        /// </exception>
        public void SignField(PdfFile destination, string qualifiedName, PdfDocumentSignatureSettings settings)
        {
            byte[] name = Encoding.UTF8.GetBytes(qualifiedName);

            UInt32 result = NativeMethods.Document_SignField(Handle, destination.Handle, name, new UIntPtr((uint)name.Length), settings.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Enable encryption on the current document using the specified settings.
        /// </summary>
        /// <param name="settings">Encryption parameters.</param>
        public void AddEncryption(PdfDocumentEncryptionSettings settings)
        {
            UInt32 result = NativeMethods.Document_AddEncryption(Handle, settings.Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Remove any encryption from the current document.
        /// </summary>
        public void RemoveEncryption()
        {
            UInt32 result = NativeMethods.Document_RemoveEncryption(Handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }
        }

        /// <summary>
        /// Get the user access permissions of the encrypted document. Each flag that is set grants its action.
        /// </summary>
        /// <remarks>
        /// The permissions apply when \ref PdfSyntax.PdfFile.EncryptionAccess is
        /// <see cref="PdfEncryptionAccessType.User"/>.
        /// </remarks>
        /// <returns>Permission flags on success, throws exception on failure</returns>
        /// <exception cref="PdfInvalidOperationException">The document is not encrypted.</exception>
        public PdfUserAccessPermissionFlags GetUserAccessPermissions()
        {
            UInt32 result = NativeMethods.Document_GetUserAccessPermissions(Handle, out Int32 data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return (PdfUserAccessPermissionFlags)data;
        }

        /// <summary>
        /// Get document information dictionary containing metadata about the PDF document.
        /// </summary>
        /// <returns>Handle to existing \ref PdfDocumentInfo instance on success, throws exception on failure</returns>
        public PdfDocumentInfo GetDocumentInfo()
        {
            UInt32 result = NativeMethods.Document_GetDocumentInfo(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfDocumentInfo(data);
        }

        /// <summary>
        /// Attach a document information dictionary to the document.
        /// </summary>
        /// <remarks>
        /// The trailer stores an indirect reference, see <see cref="PdfDocumentInfo.CreateFromDocument"/>.
        /// </remarks>
        /// <param name="documentInfo">The document information dictionary to attach.</param>
        public void SetDocumentInfo(PdfDocumentInfo documentInfo)
        {
            if (documentInfo == null) {
                throw new ArgumentNullException(nameof(documentInfo));
            }

            UInt32 result = NativeMethods.Document_SetDocumentInfo(Handle, documentInfo.Handle);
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
