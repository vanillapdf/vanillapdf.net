using NUnit.Framework;
using NUnit.Framework.Legacy;
using System.IO;
using System.Linq;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSyntax
{
    [TestFixture]
    public class PdfObjectTest
    {
        [Test]
        public void Hash_SameContent_IsEqual()
        {
            using var first = PdfIntegerObject.Create();
            using var second = PdfIntegerObject.Create();

            first.IntegerValue = 42;
            second.IntegerValue = 42;

            ClassicAssert.AreEqual(first.Hash, second.Hash);
        }

        [Test]
        public void Hash_DifferentContent_Differs()
        {
            using var first = PdfIntegerObject.Create();
            using var second = PdfIntegerObject.Create();

            first.IntegerValue = 42;
            second.IntegerValue = 43;

            ClassicAssert.AreNotEqual(first.Hash, second.Hash);
        }

        [Test]
        public void Hash_RepeatedCalls_AreStable()
        {
            using var integerObject = PdfIntegerObject.Create();
            integerObject.IntegerValue = 42;

            ClassicAssert.AreEqual(integerObject.Hash, integerObject.Hash);
        }

        [Test]
        public void IndirectObject_ReportsObjectAndGenerationNumber()
        {
            using var file = PdfFile.Open(Path.Combine("Resources", "minimalist.pdf"));
            file.Initialize();

            using var chain = file.XrefChain;
            using var xref = chain.First();
            using var trailer = xref.GetTrailerDictionary();
            // The trailer of minimalist.pdf references the catalog as /Root 1 0 R
            using var root = trailer.FindAs<PdfDictionaryObject>("Root");

            ClassicAssert.IsTrue(root.IsIndirect);
            ClassicAssert.AreEqual(1UL, root.ObjectNumber);
            ClassicAssert.AreEqual((ushort)0, root.GenerationNumber);
        }

        [Test]
        public void DirectObject_IsNotIndirect()
        {
            using var integerObject = PdfIntegerObject.Create();

            ClassicAssert.IsFalse(integerObject.IsIndirect);
            Assert.Throws<PdfInvalidOperationException>(() => _ = integerObject.ObjectNumber);
            Assert.Throws<PdfInvalidOperationException>(() => _ = integerObject.GenerationNumber);
        }
    }
}
