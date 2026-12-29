using System;
using System.Threading;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// Base class for syntactic tokens
    /// </summary>
    public class PdfObject : IDisposable
    {
        // Longest chain of indirect references followed before giving up on a malformed file.
        // For comparison, MuPDF stops after 10 steps and iText after 31.
        internal const int MaxReferenceChainLength = 32;

        private PdfObjectSafeHandle _objectHandle;

        /// <summary>
        /// Handle to the object as a generic PDF object.
        ///
        /// A derived type holds its own typed handle, and most of its calls only need that one.
        /// The generic handle costs one more native call and one more SafeHandle, so a derived
        /// type creates it from the typed handle on first use instead of in the constructor.
        /// </summary>
        internal PdfObjectSafeHandle ObjectHandle => Volatile.Read(ref _objectHandle) ?? InitializeObjectHandle();

        internal PdfObject(PdfObjectSafeHandle handle)
        {
            _objectHandle = handle;
        }

        /// <summary>
        /// Constructor for derived types, which create the generic handle on first use
        /// through <see cref="CreateObjectHandle"/>.
        /// </summary>
        private protected PdfObject()
        {
        }

        /// <summary>
        /// Create the generic handle from the typed handle of a derived type.
        /// </summary>
        private protected virtual PdfObjectSafeHandle CreateObjectHandle()
        {
            throw new InvalidOperationException("The object was created without a handle");
        }

        // Thread-safe lazy creation without a lock:
        // - Readers use Volatile.Read, so a thread that sees the handle also sees its fields.
        //   A plain read may be reordered on ARM64, which could expose a half-initialized handle.
        // - CompareExchange publishes the handle with a full memory barrier, and only if the
        //   field is still null, so exactly one handle wins when threads race on first use.
        // - The losing thread releases its own handle. LazyInitializer.EnsureInitialized would
        //   drop it unreleased, leaving the native object to the finalizer.
        // PdfStringObject.StringHandle uses the same pattern.
        private PdfObjectSafeHandle InitializeObjectHandle()
        {
            var created = CreateObjectHandle();

            // Another thread may have created it first; keep that one and release ours.
            var existing = Interlocked.CompareExchange(ref _objectHandle, created, null);
            if (existing != null) {
                created.Dispose();
                return existing;
            }

            return created;
        }

        /// <summary>
        /// Offset of the object in the source document
        /// </summary>
        public Int64 Offset => GetOffset();

        /// <summary>
        /// Hash value computed from the content of the object.
        /// </summary>
        public virtual UInt64 Hash
        {
            get { return GetHash(); }
        }

        /// <summary>
        /// True if the object is an indirect object, which has an entry in the cross-reference table,
        /// either directly in the file or inside a compressed object stream.
        /// A direct object, such as a dictionary written inline as a value of another dictionary,
        /// or an object that has not been added to a file yet, is not indirect.
        /// </summary>
        public bool IsIndirect
        {
            get { return GetIsIndirect(); }
        }

        /// <summary>
        /// The object number of an indirect object.
        /// Throws <see cref="PdfInvalidOperationException"/> when the object is not indirect (see <see cref="IsIndirect"/>).
        /// </summary>
        public UInt64 ObjectNumber
        {
            get { return GetObjectNumber(); }
        }

        /// <summary>
        /// The generation number of an indirect object.
        /// Throws <see cref="PdfInvalidOperationException"/> when the object is not indirect (see <see cref="IsIndirect"/>).
        /// </summary>
        public UInt16 GenerationNumber
        {
            get { return GetGenerationNumber(); }
        }

        /// <summary>
        /// Get derived type of current object
        /// </summary>
        /// <returns>Type of derived object on success, throws exception on failure</returns>
        public PdfObjectType GetObjectType()
        {
            UInt32 result = NativeMethods.Object_GetObjectType(ObjectHandle, out PdfObjectType data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return EnumUtil<PdfObjectType>.CheckedCast(data);
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            using (var buffer = ToStringInternal()) {
                return buffer.StringData;
            }
        }

        private Int64 GetOffset()
        {
            UInt32 result = NativeMethods.Object_GetOffset(ObjectHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetErrorException(result);
            }

            return data;
        }

        private bool GetIsIndirect()
        {
            UInt32 result = NativeMethods.Object_IsIndirect(ObjectHandle, out bool data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private UInt64 GetObjectNumber()
        {
            UInt32 result = NativeMethods.Object_GetObjectNumber(ObjectHandle, out UInt64 data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private UInt16 GetGenerationNumber()
        {
            UInt32 result = NativeMethods.Object_GetGenerationNumber(ObjectHandle, out UInt16 data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data;
        }

        private UInt64 GetHash()
        {
            UInt32 result = NativeMethods.Object_Hash(ObjectHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return data.ToUInt64();
        }

        private PdfBuffer ToStringInternal()
        {
            UInt32 result = NativeMethods.Object_ToString(ObjectHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(data);
        }

        /// <summary>
        /// Get a PDF data representation of the current object
        /// </summary>
        /// <returns>A new instance of PdfBuffer with PDF data representation, throws exception on failure</returns>
        public PdfBuffer ToPdf()
        {
            UInt32 result = NativeMethods.Object_ToPdf(ObjectHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfBuffer(data);
        }

        /// <summary>
        /// Get object attribute list attached to this PDF object
        /// </summary>
        /// <returns>A new instance of PdfObjectAttributeList attached to the PDF object, throws exception on failure</returns>
        public PdfObjectAttributeList GetAttributeList()
        {
            UInt32 result = NativeMethods.Object_GetAttributeList(ObjectHandle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfObjectAttributeList(data);
        }

        /// <summary>
        /// Resolves indirect references and returns the resolved object.
        /// The caller must dispose the returned object.
        /// </summary>
        /// <remarks>
        /// Returns <paramref name="obj"/> itself if it is not an indirect reference.
        /// Otherwise <paramref name="obj"/> is not disposed and still belongs to the caller.
        /// </remarks>
        /// <exception cref="PdfManagedException">Thrown if the chain of indirect references is too long.</exception>
        public static PdfObject Resolve(PdfObject obj)
        {
            if (obj.GetObjectType() != PdfObjectType.IndirectReference) {
                return obj;
            }

            return ResolveOwned(GetReferencedObject(obj), MaxReferenceChainLength - 1);
        }

        /// <summary>
        /// Creates a resolved PdfObject directly from a handle.
        /// Takes ownership of the handle and disposes intermediates internally.
        /// </summary>
        private protected static PdfObject ResolveRaw(PdfObjectSafeHandle handle)
        {
            return ResolveOwned(new PdfObject(handle), MaxReferenceChainLength);
        }

        // Takes ownership of the object and disposes every reference it follows.
        // The limit stops a reference cycle, which would otherwise never end.
        internal static PdfObject ResolveOwned(PdfObject obj, int remainingReferences)
        {
            using (var current = new OwnershipGuard<PdfObject>(obj)) {
                while (current.Value.GetObjectType() == PdfObjectType.IndirectReference) {
                    if (remainingReferences == 0) {
                        throw CreateReferenceChainException();
                    }

                    current.Reset(GetReferencedObject(current.Value));
                    remainingReferences--;
                }

                return current.Release();
            }
        }

        internal static PdfManagedException CreateReferenceChainException()
        {
            return new PdfManagedException($"Indirect reference chain exceeds {MaxReferenceChainLength} references, possibly a cycle.");
        }

        private static PdfObject GetReferencedObject(PdfObject obj)
        {
            using (var reference = PdfIndirectReferenceObject.FromObject(obj)) {
                return reference.ReferencedObject;
            }
        }

        /// <inheritdoc/>

        public virtual void Dispose()
        {
            // Only the handle that was created, if any
            Volatile.Read(ref _objectHandle)?.Dispose();
        }
    }
}
