using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using vanillapdf.net.Interop;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfUtils
{
    /// <summary>
    /// Serves as container for transferring arbitrary binary data
    /// </summary>
    /// <remarks>
    /// <para>
    /// Performance comparison (GCHandle.Alloc vs fixed + Buffer.MemoryCopy):
    /// </para>
    /// <code>
    /// | Method               | Data Size | Before (GCHandle) | After (fixed) | Improvement |
    /// |----------------------|-----------|-------------------|---------------|-------------|
    /// | CreateFromData_Small |     100 B |           ~363 ns |       ~344 ns |   5% faster |
    /// | CreateFromData_Medium|     10 KB |           ~494 ns |       ~487 ns |   1% faster |
    /// | CreateFromData_Large |      1 MB |         ~41.5 us  |      ~44.5 us |     similar |
    /// | GetData_Small        |     100 B |            ~83 ns |        ~36 ns |  57% faster |
    /// | GetData_Medium       |     10 KB |           ~632 ns |       ~543 ns |  14% faster |
    /// | GetData_Large        |      1 MB |        ~85-93 us  |       ~103 us |     similar |
    /// </code>
    /// <para>
    /// GetData copy (fixed + Buffer.MemoryCopy vs ReadOnlySpan&lt;byte&gt;.ToArray), net10.0, same allocations:
    /// </para>
    /// <code>
    /// | Method          | Data Size | MemoryCopy | ToArray  | Improvement |
    /// |-----------------|-----------|------------|----------|-------------|
    /// | GetData_Small   |     100 B |     ~47 ns |   ~40 ns |     similar |
    /// | GetData_Medium  |     10 KB |    ~787 ns |  ~636 ns |     similar |
    /// | GetData_Large   |      1 MB |   ~99.6 us | ~98.1 us |     similar |
    /// </code>
    /// <para>
    /// GetDataString optimization (direct native memory read vs byte[] allocation):
    /// </para>
    /// <code>
    /// | Method                | Size  | Before          | After           | Improvement              |
    /// |-----------------------|-------|-----------------|-----------------|--------------------------|
    /// | GetStringData_Small   | 100 c |  ~53 ns, 352 B  |  ~44 ns, 224 B  | 18% faster, 36% less mem |
    /// | GetStringData_Medium  | 10K c | ~1595 ns, 30 KB | ~1016 ns, 20 KB | 36% faster, 33% less mem |
    /// </code>
    /// <para>
    /// Key optimizations:
    /// - Replaced GCHandle.Alloc with fixed statement for pinning
    /// - Replaced native Buffer_CopyTo with a managed copy from the native pointer (eliminates P/Invoke overhead)
    /// - CreateFromData(ReadOnlySpan&lt;byte&gt;), CopyTo(Span&lt;byte&gt;) and TryCopyTo transfer data without an intermediate byte[]
    /// - GetDataString reads directly from native memory, avoiding intermediate byte[] allocation
    /// </para>
    /// </remarks>
    public class PdfBuffer : IDisposable, IEquatable<PdfBuffer>
    {
        private bool _disposed;

        // Also the lock object of this buffer. Native memory returned by Buffer_GetData is read
        // after the native call has returned, so every access locks on the Handle to keep Dispose
        // or SetData from freeing that memory meanwhile. Being internal, nothing else locks on it.
        internal PdfBufferSafeHandle Handle { get; }

        internal PdfBuffer(PdfBufferSafeHandle handle)
        {
            Handle = handle;
        }

        static PdfBuffer()
        {
            RuntimeHelpers.RunClassConstructor(typeof(PdfBufferSafeHandle).TypeHandle);
        }

        /// <summary>
        /// Binary data that are stored in the buffer
        /// </summary>
        public byte[] Data
        {
            get { return GetData(); }
            set { SetData(value); }
        }

        /// <summary>
        /// Number of bytes in the buffer.
        /// Reading it does not copy the data, unlike <c>Data.Length</c>.
        /// </summary>
        public int Length => GetLength();

        /// <summary>
        /// True if the buffer contains no data.
        /// </summary>
        public bool IsEmpty => GetLength() == 0;

        /// <summary>
        /// Read and modify the values at the specific offset within the buffer
        /// </summary>
        /// <param name="i">Offset of the byte within the buffer</param>
        /// <returns>Byte data representation of the value at the specific offset</returns>
        public byte this[int i]
        {
            get { return GetData(i); }
            set { SetData(i, value); }
        }

        /// <summary>
        /// ASCII string representation of the binary data
        /// </summary>
        /// <remarks>
        /// Every byte above 127 reads back as '?', and every non-ASCII character is written as '?'.
        /// For the text of a PDF string object use <see cref="PdfSyntax.PdfStringObject.TextValue"/>.
        /// </remarks>
        public string StringData
        {
            get { return GetDataString(); }
            set { SetDataString(value); }
        }

        /// <summary>
        /// Create a new instance of \ref PdfBuffer with default value
        /// </summary>
        /// <returns>New instance of \ref PdfBuffer on success, throws exception on failure</returns>
        public static PdfBuffer Create()
        {
            UInt32 result = NativeMethods.Buffer_Create(out PdfBufferSafeHandle handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(handle);
        }

        /// <summary>
        /// Create a new instance of \ref PdfBuffer with specified data within a single call
        /// </summary>
        /// <param name="data">Source data to initialize the buffer with</param>
        /// <returns>New instance of \ref PdfBuffer on success, throws exception on failure</returns>
        public static PdfBuffer CreateFromData(byte[] data) => CreateFromData(data.AsSpan());

        /// <summary>
        /// Create a new instance of \ref PdfBuffer with specified data within a single call
        /// </summary>
        /// <param name="data">Source data span to initialize the buffer with</param>
        /// <returns>New instance of \ref PdfBuffer on success, throws exception on failure</returns>
        public static unsafe PdfBuffer CreateFromData(ReadOnlySpan<byte> data)
        {
            // An empty span yields a null pointer from fixed; native accepts a
            // null pointer with zero length, so no sentinel is required.
            fixed (byte* ptr = data) {
                UInt32 result = NativeMethods.Buffer_CreateFromData((IntPtr)ptr, new UIntPtr((uint)data.Length), out PdfBufferSafeHandle handle);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetLastErrorException(result);
                }

                return new PdfBuffer(handle);
            }
        }

        /// <summary>
        /// Create a new instance of \ref PdfBuffer with the data decoded from base64 text
        /// </summary>
        /// <param name="base64">Base64 text in the standard alphabet with padding (RFC 4648, section 4). Spaces, tabs and line breaks are skipped.</param>
        /// <returns>New instance of \ref PdfBuffer on success, throws exception on failure</returns>
        /// <exception cref="PdfParameterValueException">The text is not valid base64.</exception>
        public static PdfBuffer CreateFromBase64(PdfBuffer base64)
        {
            if (base64 == null) {
                throw new ArgumentNullException(nameof(base64));
            }

            UInt32 result = NativeMethods.Buffer_FromBase64(base64.Handle, out PdfBufferSafeHandle handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(handle);
        }

        private unsafe byte[] GetData()
        {
            lock (Handle) {
                if (_disposed) throw new ObjectDisposedException(nameof(PdfBuffer));

                UInt32 result = NativeMethods.Buffer_GetData(Handle, out IntPtr data, out UIntPtr size);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetErrorException(result);
                }

                int sizeConverted = Convert.ToInt32(size.ToUInt64());
                return new ReadOnlySpan<byte>((void*)data, sizeConverted).ToArray();
            }
        }

        /// <summary>
        /// Copy the data into a new array.
        /// </summary>
        /// <returns>A new array with a copy of the data; changing it does not change the buffer.</returns>
        public byte[] ToArray()
        {
            return GetData();
        }

        /// <summary>
        /// Copy the data into memory provided by the caller, without allocating.
        /// </summary>
        /// <param name="destination">Destination for the data. It must be at least <see cref="Length"/> bytes long.</param>
        /// <returns>Number of bytes copied, which is the <see cref="Length"/> of the buffer.</returns>
        /// <exception cref="ArgumentException">The destination is shorter than the data.</exception>
        public int CopyTo(Span<byte> destination)
        {
            if (!TryCopyTo(destination, out int bytesWritten)) {
                throw new ArgumentException("Destination is shorter than the data", nameof(destination));
            }

            return bytesWritten;
        }

        /// <summary>
        /// Copy the data into memory provided by the caller, without allocating.
        /// </summary>
        /// <param name="destination">Destination for the data.</param>
        /// <param name="bytesWritten">Number of bytes copied, which is the <see cref="Length"/> of the buffer; zero when the destination is too short.</param>
        /// <returns>True if the data was copied; false if the destination is shorter than the data, in which case nothing is copied.</returns>
        public unsafe bool TryCopyTo(Span<byte> destination, out int bytesWritten)
        {
            lock (Handle) {
                if (_disposed) throw new ObjectDisposedException(nameof(PdfBuffer));

                UInt32 result = NativeMethods.Buffer_GetData(Handle, out IntPtr data, out UIntPtr size);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetErrorException(result);
                }

                int sizeConverted = Convert.ToInt32(size.ToUInt64());
                if (destination.Length < sizeConverted) {
                    bytesWritten = 0;
                    return false;
                }

                new ReadOnlySpan<byte>((void*)data, sizeConverted).CopyTo(destination);
                bytesWritten = sizeConverted;
                return true;
            }
        }

        private int GetLength()
        {
            lock (Handle) {
                if (_disposed) throw new ObjectDisposedException(nameof(PdfBuffer));

                UInt32 result = NativeMethods.Buffer_GetData(Handle, out IntPtr _, out UIntPtr size);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetErrorException(result);
                }

                return Convert.ToInt32(size.ToUInt64());
            }
        }

        private byte GetData(int offset)
        {
            lock (Handle) {
                if (_disposed) throw new ObjectDisposedException(nameof(PdfBuffer));

                UInt32 result = NativeMethods.Buffer_GetData(Handle, out IntPtr data, out UIntPtr size);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetErrorException(result);
                }

                // TODO: might overflow
                var rawSize = size.ToUInt64();
                var sizeConverted = Convert.ToInt32(rawSize);

                // Reading outside of the native buffer would read arbitrary memory
                if (offset < 0 || offset >= sizeConverted) {
                    throw new ArgumentOutOfRangeException(nameof(offset), offset, $"Data length is {sizeConverted}");
                }

                return Marshal.ReadByte(data, offset);
            }
        }

        private void SetData(byte[] data) => SetData(data.AsSpan());

        private unsafe void SetData(ReadOnlySpan<byte> data)
        {
            lock (Handle) {
                if (_disposed) throw new ObjectDisposedException(nameof(PdfBuffer));

                // An empty span yields a null pointer from fixed; native accepts a
                // null pointer with zero length, so no sentinel is required.
                fixed (byte* ptr = data) {
                    UInt32 result = NativeMethods.Buffer_SetData(Handle, (IntPtr)ptr, new UIntPtr((uint)data.Length));
                    if (result != PdfReturnValues.ERROR_SUCCESS) {
                        throw PdfErrors.GetLastErrorException(result);
                    }
                }
            }
        }

        private void SetData(int offset, byte value)
        {
            // Currently there is no native API for such functionality
            // It's not really that big of a overhead, so let's use existing functions

            // The lock is reentrant, so holding it across the read and the write
            // keeps another thread from changing the data in between
            lock (Handle) {
                // Read the existing data into buffer
                var currentData = GetData();

                if (offset < 0 || offset >= currentData.Length) {
                    throw new ArgumentOutOfRangeException(nameof(offset), offset, $"Data length is {currentData.Length}");
                }

                // Adjust the value at the offset
                currentData[offset] = value;

                // Set the new data
                SetData(currentData);
            }
        }

        private unsafe string GetDataString()
        {
            lock (Handle) {
                if (_disposed) throw new ObjectDisposedException(nameof(PdfBuffer));

                UInt32 result = NativeMethods.Buffer_GetData(Handle, out IntPtr data, out UIntPtr size);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetErrorException(result);
                }

                int sizeConverted = Convert.ToInt32(size.ToUInt64());
                if (sizeConverted == 0) {
                    return string.Empty;
                }

                // Read directly from native memory to avoid byte[] allocation
                return Encoding.ASCII.GetString((byte*)data, sizeConverted);
            }
        }

        private void SetDataString(string data)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(data);
            SetData(bytes);
        }

        /// <summary>
        /// Custom equality operator to compare buffer contents
        /// </summary>
        /// <param name="other">Other buffer to be compared</param>
        /// <returns>True when the buffer data are equal, false if not equal, throws exception on failure</returns>
        public bool Equals(PdfBuffer other)
        {
            if (other == null) {
                return false;
            }

            UInt32 result = NativeMethods.Buffer_Equals(Handle, other.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        /// <summary>
        /// Custom hash value calculation
        /// </summary>
        /// <returns>Integral value representing hash of the binary data</returns>
        public UInt64 Hash()
        {
            UInt32 result = NativeMethods.Buffer_Hash(Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data.ToUInt64();
        }

        /// <summary>
        /// Encode the data as base64 text, in the standard alphabet with padding and without line breaks
        /// </summary>
        /// <returns>New instance of \ref PdfBuffer with the encoded text on success, throws exception on failure</returns>
        public PdfBuffer ToBase64()
        {
            UInt32 result = NativeMethods.Buffer_ToBase64(Handle, out PdfBufferSafeHandle handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(handle);
        }

        /// <summary>
        /// Create a new instance of \ref PdfInputStream from the current data of the \ref PdfBuffer
        /// </summary>
        /// <returns>New instance of \ref PdfInputStream on success, throws exception on failure</returns>
        public PdfInputStream ToInputStream()
        {
            UInt32 result = NativeMethods.Buffer_ToInputStream(Handle, out PdfInputStreamSafeHandle handle);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfInputStream(handle);
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            if (obj is PdfBuffer) {
                return Equals(obj as PdfBuffer);
            }

            return base.Equals(obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return (int)Hash();
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return StringData;
        }

        /// <inheritdoc/>

        public void Dispose()
        {
            lock (Handle) {
                if (_disposed) return;
                _disposed = true;
                Handle?.Dispose();
            }
        }

    }
}
