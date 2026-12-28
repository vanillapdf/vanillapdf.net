using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using System.Text;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSyntax
{
    [TestFixture]
    public class PdfNameObjectTest
    {
        private static readonly string SourcePath = Path.Combine("Resources", "19005-1_FAQ.PDF");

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

        [TestCase("Fönt")]
        [TestCase("字体")]
        public void TestCreateFromTextStoresUtf8Bytes(string text)
        {
            using var name = PdfNameObject.CreateFromText(text);
            using var value = name.Value;

            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(text), value.Data);
            ClassicAssert.AreEqual(text, name.TextValue);
        }

        [Test]
        public void TestCreateFromTextIsEscapedInPdfSyntax()
        {
            // PDF spec 7.3.5: bytes outside the regular characters are written as #xx.
            // Native writes the name without the leading solidus.
            using var name = PdfNameObject.CreateFromText("Fönt");

            ClassicAssert.AreEqual("F#C3#B6nt", name.ToString());
        }

        [TestCase("Fönt")]
        [TestCase("字体")]
        public void TestCreateFromTextRoundTripsThroughSave(string text)
        {
            using var source = PdfFile.Open(SourcePath);
            source.Initialize();
            using var document = PdfDocument.OpenFile(source);

            using (var page = document.GetPage(1))
            using (var pageDictionary = page.BaseObject)
            using (var key = PdfNameObject.CreateFromText(text))
            using (var value = PdfIntegerObject.Create()) {
                value.IntegerValue = 42;
                pageDictionary.Insert(key, value);
            }

            using var stream = document.SaveToMemory();
            using var reopened = stream.OpenInitialized();
            using var reopenedDocument = PdfDocument.OpenFile(reopened);
            using var reopenedPage = reopenedDocument.GetPage(1);
            using var reopenedDictionary = reopenedPage.BaseObject;

            using var lookupKey = PdfNameObject.CreateFromText(text);
            using var found = reopenedDictionary.FindAs<PdfIntegerObject>(lookupKey);
            ClassicAssert.AreEqual(42, found.IntegerValue);

            bool keyFound = false;
            foreach (var key in reopenedDictionary.Keys) {
                using (key) {
                    keyFound |= key.TextValue == text;
                }
            }

            ClassicAssert.IsTrue(keyFound);
        }

        [Test]
        public void TestTextValueInvalidBytesDecodeAsReplacementCharacter()
        {
            // A name written in Windows-1252 by an older producer: "Fönt" with ö as 0xF6
            using var buffer = PdfBuffer.CreateFromData(new byte[] { 0x46, 0xF6, 0x6E, 0x74 });
            using var name = PdfNameObject.Create();
            name.Value = buffer;

            ClassicAssert.AreEqual("F�nt", name.TextValue);
        }

        [Test]
        public void TestCreateFromTextAtLengthLimit()
        {
            // 63 two-byte characters and one ASCII character: 127 bytes
            string text = new string('ö', 63) + "a";
            using var name = PdfNameObject.CreateFromText(text);

            ClassicAssert.AreEqual(text, name.TextValue);
        }

        [Test]
        public void TestCreateFromTextOverLengthLimitThrows()
        {
            // 64 two-byte characters: 128 bytes
            string text = new string('ö', 64);

            Assert.Throws<ArgumentException>(() => PdfNameObject.CreateFromText(text));
        }

        [Test]
        public void TestCreateFromTextWithNulThrows()
        {
            Assert.Throws<ArgumentException>(() => PdfNameObject.CreateFromText("F\0nt"));
        }

        [Test]
        public void TestCreateFromTextWithUnpairedSurrogateThrows()
        {
            Assert.Throws<ArgumentException>(() => PdfNameObject.CreateFromText("F\uD800nt"));
        }

        [Test]
        public void TestCreateFromTextNullThrows()
        {
            Assert.Throws<ArgumentNullException>(() => PdfNameObject.CreateFromText(null!));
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
