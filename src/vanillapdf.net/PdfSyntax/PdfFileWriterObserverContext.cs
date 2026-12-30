using System;
using System.Runtime.InteropServices;
using System.Threading;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// File writer observer context is used for transferring user data through file serialization process
    /// </summary>
    /// <remarks>
    /// The context stays in memory until <see cref="Dispose"/> is called; the garbage collector
    /// does not release it. Dispose it only after the last write with an observer created from it.
    /// </remarks>
    public abstract class PdfFileWriterObserverContext : IDisposable
    {
        // A field and not a property: GCHandle is a struct, and Free has to clear this value, not a copy
        private GCHandle _handle;
        private int _disposed;

        /// <summary>
        /// Allocates a new handle to be used as a callback parameter
        /// </summary>
        public PdfFileWriterObserverContext()
        {
            _handle = GCHandle.Alloc(this);
        }

        /// <summary>
        /// Callback function is used to initialize necessary user-specific data
        /// </summary>
        /// <param name="data">Handle to destination stream</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnInitializing(PdfInputOutputStream data);

        /// <summary>
        /// Callback function is used to cleanup necessary user-specific data
        /// </summary>
        /// <param name="data">Handle to destination stream</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnFinalizing(PdfInputOutputStream data);

        /// <summary>
        /// Callback function is called before writing every indirect object
        /// </summary>
        /// <param name="data">Handle to object currently being serialized</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnBeforeObjectWrite(PdfObject data);

        /// <summary>
        /// Callback function is called after writing every indirect object
        /// </summary>
        /// <param name="data">Handle to object currently being serialized</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnAfterObjectWrite(PdfObject data);

        /// <summary>
        /// Callback function is called before adjusting offset of indirect object
        /// </summary>
        /// <param name="data">Handle to object currently being serialized</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnBeforeObjectOffsetRecalculation(PdfObject data);

        /// <summary>
        /// Callback function is called after adjusting offset of indirect object
        /// </summary>
        /// <param name="data">Handle to object currently being serialized</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnAfterObjectOffsetRecalculation(PdfObject data);

        /// <summary>
        /// Callback function is called before adjusting offset of cross-reference entry
        /// </summary>
        /// <param name="data">Handle to cross-reference entry currently being serialized</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnBeforeEntryOffsetRecalculation(PdfXrefEntry data);

        /// <summary>
        /// Callback function is called after adjusting offset of cross-reference entry
        /// </summary>
        /// <param name="data">Handle to cross-reference entry currently being serialized</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnAfterEntryOffsetRecalculation(PdfXrefEntry data);

        /// <summary>
        /// Callback function is called before flushing data into the outputstream
        /// </summary>
        /// <param name="data">Handle to destination stream</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnBeforeOutputFlush(PdfInputOutputStream data);

        /// <summary>
        /// Callback function is called after flushing data into the outputstream
        /// </summary>
        /// <param name="data">Handle to destination stream</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the file serialization will be terminated</returns>
        public abstract UInt32 OnAfterOutputFlush(PdfInputOutputStream data);

        /// <summary>
        /// Release the context. Calling it again has no effect.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) {
                _handle.Free();
            }

            GC.SuppressFinalize(this);
        }

        // Pointer passed to native code as the user data of the callbacks
        internal IntPtr GetUserData()
        {
            if (Volatile.Read(ref _disposed) != 0) {
                throw new ObjectDisposedException(GetType().Name);
            }

            return GCHandle.ToIntPtr(_handle);
        }
    }
}
