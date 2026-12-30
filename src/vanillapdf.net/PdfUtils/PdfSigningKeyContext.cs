using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace vanillapdf.net.PdfUtils
{
    /// <summary>
    /// Signing key context is used for transferring user data through Signature process
    /// </summary>
    /// <remarks>
    /// The context stays in memory until <see cref="Dispose"/> is called; the garbage collector
    /// does not release it. Dispose it only after the last signing with a key created from it.
    /// </remarks>
    public abstract class PdfSigningKeyContext : IDisposable
    {
        // A field and not a property: GCHandle is a struct, and Free has to clear this value, not a copy
        private GCHandle _handle;
        private int _disposed;

        /// <summary>
        /// Allocates a new handle to be used as a callback parameter
        /// </summary>
        public PdfSigningKeyContext()
        {
            _handle = GCHandle.Alloc(this);
        }

        /// <summary>
        /// This function is called to seed and initialize signing engine
        /// </summary>
        /// <param name="digest">Hash algorithm to be using to compute signature</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the signature calculation is terminated</returns>
        public abstract UInt32 Initialize(PdfMessageDigestAlgorithmType digest);

        /// <summary>
        /// This function is called to sequentially to calculate hash of a potentially very long data content
        /// </summary>
        /// <param name="buffer">Additional data to be calculated hash from</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the signature calculation is terminated</returns>
        public abstract UInt32 Update(PdfBuffer buffer);

        /// <summary>
        /// Calculate the signature from the data provided by the \ref Update function
        /// </summary>
        /// <param name="buffer">Resulting signature data structure in the ASN.1 DER structure</param>
        /// <returns>PdfReturnValues.ERROR_SUCCESS on success, other value means error and the signature calculation is terminated</returns>
        public abstract UInt32 Final(out PdfBuffer buffer);

        /// <summary>
        /// Cleanup and release allocated resources required for signature calculation
        /// </summary>
        public abstract UInt32 Cleanup();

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
