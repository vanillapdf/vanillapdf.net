using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace vanillapdf.net.PdfUtils
{
    /// <summary>
    /// 
    /// </summary>
    /// <remarks>
    /// The context stays in memory until <see cref="Dispose"/> is called; the garbage collector
    /// does not release it. Dispose it only after <see cref="PdfLogging.Shutdown"/>.
    /// </remarks>
    public abstract class PdfCallbackLoggerContext : IDisposable
    {
        // A field and not a property: GCHandle is a struct, and Free has to clear this value, not a copy
        private GCHandle _handle;
        private int _disposed;

        /// <summary>
        /// Allocates a new handle to be used as a callback parameter
        /// </summary>
        public PdfCallbackLoggerContext()
        {
            _handle = GCHandle.Alloc(this);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="severity"></param>
        /// <param name="payload"></param>
        public abstract void SinkLog(PdfLoggingSeverity severity, string payload);

        /// <summary>
        /// 
        /// </summary>
        public abstract void SinkFlush();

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
