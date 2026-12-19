using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSyntax
{
    /// <summary>
    /// PDF text strings (PDF spec 7.9.2.2) created with CreateFromTextString
    /// and read back with TextValue.
    /// </summary>
    [TestFixture]
    public class PdfTextStringTest
    {
        private static readonly string SourcePath = Path.Combine("Resources", "19005-1_FAQ.PDF");

        [TestCase("Příliš žluťoučký kůň")]
        [TestCase("日本語")]
        public void TestNonAsciiTitleRoundTrip(string text)
        {
            ClassicAssert.AreEqual(text, SaveTitleAndReadBack(text));
        }

        [Test]
        public void TestPdfDocEncodingIsSingleByte()
        {
            // PDF spec Table D.2: é is 0xE9, the euro sign is 0xA0
            using var text = PdfLiteralStringObject.CreateFromTextString("Café €");

            byte[] expected = { 0x43, 0x61, 0x66, 0xE9, 0x20, 0xA0 };
            CollectionAssert.AreEqual(expected, GetBytes(text));
            ClassicAssert.AreEqual("Café €", text.TextValue);
        }

        [Test]
        public void TestNonPdfDocEncodingIsUtf16BigEndian()
        {
            using var text = PdfLiteralStringObject.CreateFromTextString("日本");

            byte[] expected = { 0xFE, 0xFF, 0x65, 0xE5, 0x67, 0x2C };
            CollectionAssert.AreEqual(expected, GetBytes(text));
        }

        [Test]
        public void TestSurrogatePairRoundTrip()
        {
            const string value = "Smile \U0001F600";
            using var text = PdfLiteralStringObject.CreateFromTextString(value);

            byte[] bytes = GetBytes(text);
            ClassicAssert.AreEqual(0xFE, bytes[0]);
            ClassicAssert.AreEqual(0xFF, bytes[1]);
            ClassicAssert.AreEqual(value, text.TextValue);
        }

        [TestCase("þÿ")]
        [TestCase("þÿAB")]
        [TestCase("ï»¿")]
        [TestCase("ï»¿Title")]
        public void TestByteOrderMarkCollisionUsesUtf16BigEndian(string value)
        {
            // In PDFDocEncoding these strings would start with FE FF or EF BB BF
            using var text = PdfLiteralStringObject.CreateFromTextString(value);

            byte[] bytes = GetBytes(text);
            ClassicAssert.AreEqual(0xFE, bytes[0]);
            ClassicAssert.AreEqual(0xFF, bytes[1]);
            ClassicAssert.AreEqual(value, text.TextValue);
        }

        [Test]
        public void TestReplacementCharacterUsesUtf16BigEndian()
        {
            // U+FFFD must not be encoded as one of the bytes PDFDocEncoding leaves undefined
            using var text = PdfLiteralStringObject.CreateFromTextString("A�");

            byte[] expected = { 0xFE, 0xFF, 0x00, 0x41, 0xFF, 0xFD };
            CollectionAssert.AreEqual(expected, GetBytes(text));
        }

        [Test]
        public void TestControlCharactersArePdfDocEncoding()
        {
            // PDF spec Table D.2: TAB, LF and CR keep their ASCII codes. Needs native vanillapdf#657.
            using var text = PdfLiteralStringObject.CreateFromTextString("A\tB\nC\rD");

            byte[] expected = { 0x41, 0x09, 0x42, 0x0A, 0x43, 0x0D, 0x44 };
            CollectionAssert.AreEqual(expected, GetBytes(text));
        }

        [Test]
        public void TestAccentsArePdfDocEncoding()
        {
            // PDF spec Table D.2: breve through tilde are 0x18 to 0x1F. Needs native vanillapdf#657.
            using var text = PdfLiteralStringObject.CreateFromTextString("˘ˇˆ˙˝˛˚˜");

            byte[] expected = { 0x18, 0x19, 0x1A, 0x1B, 0x1C, 0x1D, 0x1E, 0x1F };
            CollectionAssert.AreEqual(expected, GetBytes(text));
        }

        [Test]
        public void TestDecodeUtf8WithByteOrderMark()
        {
            // PDF 2.0 UTF-8 text string: byte order mark, then "Čaj"
            byte[] data = { 0xEF, 0xBB, 0xBF, 0xC4, 0x8C, 0x61, 0x6A };
            using var buffer = PdfBuffer.CreateFromData(data);
            using var text = PdfLiteralStringObject.CreateFromDecodedBuffer(buffer);

            ClassicAssert.AreEqual("Čaj", text.TextValue);
        }

        [Test]
        public void TestHexadecimalStringRoundTrip()
        {
            using var text = PdfHexadecimalStringObject.CreateFromTextString("日本語");
            ClassicAssert.AreEqual("日本語", text.TextValue);
        }

        [Test]
        public void TestEmptyString()
        {
            using var text = PdfLiteralStringObject.CreateFromTextString(string.Empty);

            CollectionAssert.IsEmpty(GetBytes(text));
            ClassicAssert.AreEqual(string.Empty, text.TextValue);
        }

        [Test]
        public void TestNullThrows()
        {
            Assert.Throws<ArgumentNullException>(CreateFromNull);
        }

        [Test]
        public void TestUnpairedSurrogateThrows()
        {
            // Built in code: the compiler stores [TestCase] strings as UTF-8 and replaces unpaired surrogates
            Assert.Throws<ArgumentException>(() => PdfLiteralStringObject.CreateFromTextString("A\uD800"));
            Assert.Throws<ArgumentException>(() => PdfHexadecimalStringObject.CreateFromTextString("\uDC00B"));
        }

        private static string SaveTitleAndReadBack(string value)
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            using var info = PdfDocumentInfo.CreateFromDocument(document);
            using var title = PdfLiteralStringObject.CreateFromTextString(value);
            info.Title = title;
            document.SetDocumentInfo(info);

            using var reopenedStream = document.SaveToMemory();
            using var reopenedFile = reopenedStream.OpenInitialized();
            using var reopened = PdfDocument.OpenFile(reopenedFile);
            using var reopenedInfo = reopened.GetDocumentInfo();
            using var reopenedTitle = reopenedInfo.Title;

            return reopenedTitle.TextValue;
        }

        private static byte[] GetBytes(PdfStringObject text)
        {
            using var buffer = text.Value;
            return buffer.Data;
        }

        private static void CreateFromNull()
        {
            PdfLiteralStringObject.CreateFromTextString(null);
        }
    }
}
