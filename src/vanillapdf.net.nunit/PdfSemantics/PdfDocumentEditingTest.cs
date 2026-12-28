using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSemantics
{
    /// <summary>
    /// Page and document level setters introduced in native 2.4.0,
    /// verified on the document read back from memory.
    /// </summary>
    [TestFixture]
    public class PdfDocumentEditingTest
    {
        private static readonly string SourcePath = Path.Combine("Resources", "19005-1_FAQ.PDF");

        [Test]
        public void TestPageGeometryRoundTrip()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var page = document.GetPage(1);

            using var cropBox = TestExtensions.CreateRectangle(10.5, 20, 500, 700.25);
            page.CropBox = cropBox;
            using var trimBox = TestExtensions.CreateRectangle(15, 25, 495, 695);
            page.TrimBox = trimBox;
            page.SetRotate(90);
            page.SetUserUnit(2.5);

            using var group = PdfTransparencyGroup.Create();
            group.SetIsolated(true);
            page.Group = group;

            using var reopenedStream = document.SaveToMemory();
            using var reopenedFile = reopenedStream.OpenInitialized();
            using var reopened = PdfDocument.OpenFile(reopenedFile);
            using var reopenedPage = reopened.GetPage(1);

            using var reopenedCropBox = reopenedPage.CropBox;
            ClassicAssert.AreEqual(10.5, reopenedCropBox.LowerLeftXReal);
            ClassicAssert.AreEqual(700.25, reopenedCropBox.UpperRightYReal);

            using var reopenedTrimBox = reopenedPage.TrimBox;
            ClassicAssert.AreEqual(495.0, reopenedTrimBox.UpperRightXReal);

            ClassicAssert.AreEqual(90, reopenedPage.GetRotate());
            ClassicAssert.AreEqual(2.5, reopenedPage.GetUserUnit());

            using var reopenedGroup = reopenedPage.Group;
            ClassicAssert.AreEqual(true, reopenedGroup.GetIsolated());
            ClassicAssert.IsNull(reopenedGroup.GetKnockout());
        }

        [Test]
        public void TestPageAttributesInheritedFromPageTree()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var page = document.GetPage(1);
            using var pageDictionary = page.BaseObject;

            using var rotateKey = PdfNameObject.CreateFromDecodedString("Rotate");
            using var cropBoxKey = PdfNameObject.CreateFromDecodedString("CropBox");
            pageDictionary.Remove(rotateKey);
            pageDictionary.Remove(cropBoxKey);

            using var parentKey = PdfNameObject.CreateFromDecodedString("Parent");
            using var parent = pageDictionary.FindAs<PdfDictionaryObject>(parentKey);
            parent.Remove(rotateKey);
            parent.Remove(cropBoxKey);

            // Without any entry the defaults apply
            ClassicAssert.AreEqual(0, page.GetRotate());
            using var mediaBox = page.MediaBox;
            using var defaultCropBox = page.CropBox;
            ClassicAssert.AreEqual(mediaBox.UpperRightXReal, defaultCropBox.UpperRightXReal);
            ClassicAssert.AreEqual(mediaBox.UpperRightYReal, defaultCropBox.UpperRightYReal);

            using var rotate = PdfIntegerObject.Create();
            rotate.IntegerValue = 270;
            parent.Insert(rotateKey, rotate);
            ClassicAssert.AreEqual(270, page.GetRotate());
        }

        [Test]
        public void TestPageBoxesAndResourcesInheritedFromPageTree()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var page = document.GetPage(1);
            using var pageDictionary = page.BaseObject;
            using var parentKey = PdfNameObject.CreateFromDecodedString("Parent");
            using var parent = pageDictionary.FindAs<PdfDictionaryObject>(parentKey);

            using var mediaBox = CreateBox(300, 400);
            using var cropBox = CreateBox(200, 250);
            using var resources = PdfDictionaryObject.Create();
            using var markerKey = PdfNameObject.CreateFromDecodedString("Marker");
            using var marker = PdfIntegerObject.Create();
            resources.Insert(markerKey, marker);
            MoveToParent(pageDictionary, parent, "MediaBox", mediaBox);
            MoveToParent(pageDictionary, parent, "CropBox", cropBox);
            MoveToParent(pageDictionary, parent, "Resources", resources);

            using var inheritedMediaBox = page.MediaBox;
            ClassicAssert.AreEqual(300, inheritedMediaBox.UpperRightXReal);
            ClassicAssert.AreEqual(400, inheritedMediaBox.UpperRightYReal);
            using var inheritedCropBox = page.CropBox;
            ClassicAssert.AreEqual(200, inheritedCropBox.UpperRightXReal);
            ClassicAssert.AreEqual(250, inheritedCropBox.UpperRightYReal);
            using var inheritedResources = page.GetResources();
            using var inheritedDictionary = inheritedResources.BaseObject;
            ClassicAssert.IsTrue(inheritedDictionary.Contains(markerKey));

            // The inherited box is a copy, only assigning it stores it on the page
            inheritedCropBox.UpperRightXReal = 150;
            using var unchangedCropBox = page.CropBox;
            ClassicAssert.AreEqual(200, unchangedCropBox.UpperRightXReal);

            page.CropBox = inheritedCropBox;
            using var ownCropBox = page.CropBox;
            ClassicAssert.AreEqual(150, ownCropBox.UpperRightXReal);
        }

        private static void MoveToParent(PdfDictionaryObject page, PdfDictionaryObject parent, string key, PdfObject value)
        {
            using var name = PdfNameObject.CreateFromDecodedString(key);
            page.Remove(name);
            parent.Insert(name, value, true);
        }

        private static PdfArrayObject CreateBox(int width, int height)
        {
            var box = PdfArrayObject.Create();
            foreach (int coordinate in new[] { 0, 0, width, height }) {
                using var number = PdfIntegerObject.Create();
                number.IntegerValue = coordinate;
                box.Append(number);
            }

            return box;
        }

        [Test]
        public void TestXrefStreamOffset()
        {
            string path = Path.Combine("Resources", "objstm_self_reference.pdf");
            byte[] data = File.ReadAllBytes(path);
            using var file = PdfFile.Open(path);
            file.Initialize();
            using var chain = file.XrefChain;
            using var xref = chain.First();

            // The offset of a cross-reference stream is the offset of its object
            int offset = (int)xref.GetOffset();
            string text = Encoding.ASCII.GetString(data, offset, 20);
            Assert.That(text, Does.Match(@"^\d+ \d+ obj"));
        }

        [Test]
        public void TestPageRotateRejectsNonRightAngle()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var page = document.GetPage(1);

            Assert.Throws<PdfParameterValueException>(() => page.SetRotate(45));
        }

        [Test]
        public void TestPageContentsAndResourcesReplacement()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var page = document.GetPage(1);

            using var contents = PdfPageContents.CreateFromDocument(document);
            page.SetContents(contents);

            using var resources = PdfResourceDictionary.Create();
            using var xobject = PdfFormXObject.CreateFromDocument(document);
            using var name = PdfNameObject.CreateFromDecodedString("Fm1");
            resources.AddXObject(name, xobject);
            page.SetResources(resources);

            using var reopenedStream = document.SaveToMemory();
            using var reopenedFile = reopenedStream.OpenInitialized();
            using var reopened = PdfDocument.OpenFile(reopenedFile);
            using var reopenedPage = reopened.GetPage(1);

            using var reopenedContents = reopenedPage.GetContents();
            using var instructions = reopenedContents.GetInstructionCollection();
            ClassicAssert.AreEqual(0, instructions.GetInstructionsSize());

            using var reopenedResources = reopenedPage.GetResources();
            ClassicAssert.AreEqual(1, reopenedResources.GetXObjectCount());
        }

        [Test]
        public void TestDocumentInfoRoundTrip()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            using var info = PdfDocumentInfo.CreateFromDocument(document);
            using var title = PdfLiteralStringObject.CreateFromDecodedString("Quarterly report");
            using var author = PdfLiteralStringObject.CreateFromDecodedString("Vanilla.PDF tests");
            using var creationDate = PdfDate.CreateEmpty();
            creationDate.Year = 2026;
            creationDate.Month = 11;
            creationDate.Day = 17;

            info.Title = title;
            info.Author = author;
            info.CreationDate = creationDate;
            info.SetTrapped(PdfDocumentTrappedType.False);

            document.SetDocumentInfo(info);

            using var reopenedStream = document.SaveToMemory();
            using var reopenedFile = reopenedStream.OpenInitialized();
            using var reopened = PdfDocument.OpenFile(reopenedFile);
            using var reopenedInfo = reopened.GetDocumentInfo();

            using var reopenedTitle = reopenedInfo.Title;
            ClassicAssert.AreEqual("Quarterly report", reopenedTitle.Value.StringData);
            using var reopenedAuthor = reopenedInfo.Author;
            ClassicAssert.AreEqual("Vanilla.PDF tests", reopenedAuthor.Value.StringData);
            ClassicAssert.IsNull(reopenedInfo.Subject);

            using var reopenedCreationDate = reopenedInfo.CreationDate;
            ClassicAssert.AreEqual(2026, reopenedCreationDate.Year);
            ClassicAssert.AreEqual(11, reopenedCreationDate.Month);
            ClassicAssert.AreEqual(17, reopenedCreationDate.Day);

            ClassicAssert.AreEqual(PdfDocumentTrappedType.False, reopenedInfo.GetTrapped());
        }

        [Test]
        public void TestSaveIncrementalPreservesOriginalBytes()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            using var info = PdfDocumentInfo.CreateFromDocument(document);
            using var title = PdfLiteralStringObject.CreateFromDecodedString("Incremental title");
            info.Title = title;
            document.SetDocumentInfo(info);

            using var stream = PdfInputOutputStream.CreateFromMemory();
            using (var destination = PdfFile.CreateStream(stream, "incremental")) {
                document.SaveIncrementalFile(destination);
            }

            Int64 length = stream.OutputPosition;
            stream.InputPosition = 0;
            byte[] saved = stream.Read(length);
            byte[] original = File.ReadAllBytes(SourcePath);

            // The update is appended after the untouched original content
            Assert.That(saved.Length, Is.GreaterThan(original.Length));
            CollectionAssert.AreEqual(original, saved.Take(original.Length).ToArray());

            using var reopenedFile = stream.OpenInitialized();
            using var reopened = PdfDocument.OpenFile(reopenedFile);
            using var reopenedInfo = reopened.GetDocumentInfo();
            using var reopenedTitle = reopenedInfo.Title;
            ClassicAssert.AreEqual("Incremental title", reopenedTitle.Value.StringData);

            // Each section has its own offset, and the update lies after the original content
            var offsets = GetXrefOffsets(reopenedFile);
            CollectionAssert.AllItemsAreUnique(offsets);
            Int64 newest = offsets.Max();
            Assert.That(newest, Is.GreaterThanOrEqualTo(original.Length));

            // The startxref at the end of the file points to the newest section
            string tail = Encoding.ASCII.GetString(saved, original.Length, saved.Length - original.Length);
            string startXref = tail.Substring(tail.LastIndexOf("startxref") + "startxref".Length).Split((char[])null, StringSplitOptions.RemoveEmptyEntries)[0];
            ClassicAssert.AreEqual(Int64.Parse(startXref), newest);
        }

        private static List<Int64> GetXrefOffsets(PdfFile file)
        {
            var offsets = new List<Int64>();
            using var chain = file.XrefChain;
            foreach (var xref in chain) {
                using (xref) {
                    offsets.Add(xref.GetOffset());
                }
            }

            return offsets;
        }

        [Test]
        public void TestRecoveredFileRejectsIncrementalSave()
        {
            // Damage a copy: the final startxref does not point to a cross-reference section
            byte[] data = File.ReadAllBytes(SourcePath);
            int offset = data.AsSpan().LastIndexOf("startxref\r\n116\r\n"u8);
            Assert.That(offset, Is.GreaterThan(0));
            "999"u8.CopyTo(data.AsSpan(offset + "startxref\r\n".Length));

            using var damaged = PdfBuffer.CreateFromData(data);
            using var stream = PdfInputOutputStream.CreateFromMemory();
            stream.WriteBuffer(damaged);

            using var file = PdfFile.OpenStream(stream, "damaged");
            ClassicAssert.IsFalse(file.Recovered);
            file.Initialize();
            ClassicAssert.IsTrue(file.Recovered);

            // The rebuilt table does not come from the file. The cross-reference streams found
            // by the recovery do, so they keep their offsets.
            CollectionAssert.Contains(GetXrefOffsets(file), -1L);

            using var document = PdfDocument.OpenFile(file);
            using var destinationStream = PdfInputOutputStream.CreateFromMemory();
            using var destination = PdfFile.CreateStream(destinationStream, "incremental");
            Assert.Throws<PdfNotSupportedException>(() => document.SaveIncrementalFile(destination));
        }
    }
}
