using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSyntax
{
    [TestFixture]
    public class PdfNameObjectTest
    {
        [Test]
        public void GettersSetters()
        {
            const string TEST_VALUE = "TEST_VALUE";

            var Buffer = PdfBuffer.Create();
            Buffer.StringData = TEST_VALUE;

            var NameObject = PdfNameObject.Create();

            NameObject.Value = Buffer;

            var checkBuffer = NameObject.Value;

            ClassicAssert.AreEqual(TEST_VALUE, checkBuffer.StringData);
        }

        [Test]
        public void NulByteIsRejected()
        {
            using var name = PdfNameObject.CreateFromDecodedString("Original");
            using var buffer = PdfBuffer.CreateFromData(new byte[] { 0x41, 0x00, 0x42 });

            Assert.Throws<PdfParameterValueException>(() => name.Value = buffer);
            ClassicAssert.AreEqual("Original", (string)name);
            Assert.Throws<PdfParameterValueException>(() => PdfNameObject.CreateFromEncodedString("A#00B"));
        }

        [Test]
        public void TestStability()
        {
            for (int i = 0; i < OneTimeSetup.STABILITY_REPEAT_COUNT; ++i) {
                PdfNameObject.Create();
            }

            GC.Collect();
        }
    }
}
