using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using vanillapdf.net.Utils;

namespace vanillapdf.net.nunit.Utils
{
    [TestFixture]
    public class OwnershipGuardTest
    {
        [Test]
        public void TestDisposeWithoutReleaseDisposesObject()
        {
            var item = new Item();
            using (var guard = new OwnershipGuard<Item>(item)) {
                ClassicAssert.AreSame(item, guard.Value);
                ClassicAssert.IsFalse(item.IsDisposed);
            }

            ClassicAssert.IsTrue(item.IsDisposed);
        }

        [Test]
        public void TestReleasedObjectIsNotDisposed()
        {
            var item = new Item();
            using (var guard = new OwnershipGuard<Item>(item)) {
                ClassicAssert.AreSame(item, guard.Release());
                ClassicAssert.IsNull(guard.Value);
            }

            ClassicAssert.IsFalse(item.IsDisposed);
        }

        [Test]
        public void TestResetDisposesPreviousObject()
        {
            var first = new Item();
            var second = new Item();
            using (var guard = new OwnershipGuard<Item>(first)) {
                guard.Reset(second);
                ClassicAssert.IsTrue(first.IsDisposed);
                ClassicAssert.IsFalse(second.IsDisposed);
                ClassicAssert.AreSame(second, guard.Value);
            }

            ClassicAssert.IsTrue(second.IsDisposed);
        }

        [Test]
        public void TestConfigureReturnsConfiguredObject()
        {
            var item = new Item();
            var configured = Ownership.Configure(item, value => value.Name = "Configured");

            ClassicAssert.AreSame(item, configured);
            ClassicAssert.AreEqual("Configured", configured.Name);
            ClassicAssert.IsFalse(configured.IsDisposed);
        }

        [Test]
        public void TestConfigureDisposesObjectOnFailure()
        {
            var item = new Item();

            Assert.Throws<InvalidOperationException>(() => Ownership.Configure(item, value => throw new InvalidOperationException()));
            ClassicAssert.IsTrue(item.IsDisposed);
        }

        private sealed class Item : IDisposable
        {
            public string Name { get; set; }

            public bool IsDisposed { get; private set; }

            public void Dispose()
            {
                IsDisposed = true;
            }
        }
    }
}
