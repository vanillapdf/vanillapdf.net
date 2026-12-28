using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSyntax
{
    [TestFixture]
    public class PdfStreamObjectTest
    {
        [Test]
        public void TestHeader()
        {
            var StreamObject = PdfStreamObject.Create();
            StreamObject.Header = PdfDictionaryObject.Create();
        }

        [Test]
        public void TestBody()
        {
            var StreamObject = PdfStreamObject.Create();
            StreamObject.Body = PdfBuffer.Create();
        }

        [Test]
        public void TestBodyEncoded()
        {
            byte[] content = Encoding.ASCII.GetBytes("q 1 0 0 1 10 20 cm Q");
            byte[] encoded = Compress(content);

            using var stream = PdfStreamObject.Create();
            using var header = stream.Header;
            using var filterKey = PdfNameObject.CreateFromDecodedString("Filter");
            using var filter = PdfNameObject.CreateFromDecodedString("FlateDecode");
            header.Insert(filterKey, filter);

            using var encodedBuffer = PdfBuffer.CreateFromData(encoded);
            stream.BodyEncoded = encodedBuffer;

            // The encoded data is kept as it is, and Body decodes it with the filter of the header
            using var readEncoded = stream.BodyEncoded;
            CollectionAssert.AreEqual(encoded, readEncoded.ToArray());
            using var readBody = stream.Body;
            CollectionAssert.AreEqual(content, readBody.ToArray());
        }

        private static byte[] Compress(byte[] data)
        {
            using var output = new MemoryStream();
            using (var compressor = new ZLibStream(output, CompressionLevel.Optimal)) {
                compressor.Write(data);
            }

            return output.ToArray();
        }

        [Test]
        public void TestStability()
        {
            for (int i = 0; i < OneTimeSetup.STABILITY_REPEAT_COUNT; ++i) {
                PdfStreamObject.Create();
            }

            GC.Collect();
        }
    }
}
