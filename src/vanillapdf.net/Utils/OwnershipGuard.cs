using System;

namespace vanillapdf.net.Utils
{
    /// <summary>
    /// Owns a disposable object until it is released to the caller. If an exception is thrown
    /// before <see cref="Release"/>, the enclosing <c>using</c> block disposes the object.
    /// </summary>
    /// <remarks>
    /// A class and not a struct: a <c>using</c> variable is read-only, so <see cref="Release"/> would
    /// change a defensive copy of the struct, and the released object would still be disposed.
    /// </remarks>
    internal sealed class OwnershipGuard<T> : IDisposable where T : class, IDisposable
    {
        public OwnershipGuard(T value)
        {
            Value = value;
        }

        /// <summary>
        /// The guarded object, still owned by the guard. Null after <see cref="Release"/>.
        /// </summary>
        public T Value { get; private set; }

        /// <summary>
        /// Hand the object over to the caller, who has to dispose it.
        /// Call it last, after everything that can throw.
        /// </summary>
        public T Release()
        {
            T released = Value;
            Value = null;
            return released;
        }

        /// <summary>
        /// Dispose the current object and guard the new one.
        /// </summary>
        public void Reset(T value)
        {
            T previous = Value;
            Value = value;
            previous?.Dispose();
        }

        public void Dispose()
        {
            Release()?.Dispose();
        }
    }

    internal static class Ownership
    {
        /// <summary>
        /// Configure a new object and return it. The object is disposed if configuring it throws.
        /// </summary>
        public static T Configure<T>(T value, Action<T> configure) where T : class, IDisposable
        {
            using (var guard = new OwnershipGuard<T>(value)) {
                configure(guard.Value);
                return guard.Release();
            }
        }
    }
}
