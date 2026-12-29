using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSemantics.Extensions;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSemantics
{
    [TestFixture]
    public class PdfMarkupAnnotationTest
    {
        private PdfFile _file;
        private PdfDocument _document;

        [SetUp]
        public void SetUp()
        {
            _file = PdfFile.Open(Path.Combine("Resources", "19005-1_FAQ.PDF"));
            _file.Initialize();
            _document = PdfDocument.OpenFile(_file);
        }

        [TearDown]
        public void TearDown()
        {
            _document?.Dispose();
            _file?.Dispose();
        }

        [TestCase(PdfAnnotationType.Text, typeof(PdfTextAnnotation))]
        [TestCase(PdfAnnotationType.FreeText, typeof(PdfFreeTextAnnotation))]
        [TestCase(PdfAnnotationType.Highlight, typeof(PdfHighlightAnnotation))]
        [TestCase(PdfAnnotationType.Underline, typeof(PdfUnderlineAnnotation))]
        [TestCase(PdfAnnotationType.Squiggly, typeof(PdfSquigglyAnnotation))]
        [TestCase(PdfAnnotationType.StrikeOut, typeof(PdfStrikeOutAnnotation))]
        [TestCase(PdfAnnotationType.Ink, typeof(PdfInkAnnotation))]
        public void TestCreateFromDocument(PdfAnnotationType type, Type expectedClass)
        {
            using var annotation = CreateMarkup(type);
            ClassicAssert.AreEqual(expectedClass, annotation.GetType());
            ClassicAssert.AreEqual(type, annotation.GetAnnotationType());

            using var dictionary = annotation.BaseObject;
            ClassicAssert.IsTrue(dictionary.IsIndirect);

            ClassicAssert.IsNull(annotation.Author);
            ClassicAssert.IsNull(annotation.ModificationDate);
            ClassicAssert.IsNull(annotation.CreationDate);
            ClassicAssert.IsNull(annotation.InReplyTo);
            ClassicAssert.IsNull(annotation.GetReplyType());
            ClassicAssert.IsNull(annotation.Page);

            using var author = PdfLiteralStringObject.CreateFromDecodedString("Reviewer");
            using var modified = CreateDate(2026);
            using var created = CreateDate(2025);
            annotation.Author = author;
            annotation.ModificationDate = modified;
            annotation.CreationDate = created;

            // The same values through the shared base class
            using var markup = PdfMarkupAnnotation.FromAnnotation(annotation);
            using var readAuthor = markup.Author;
            ClassicAssert.AreEqual("Reviewer", readAuthor.Value.StringData);
            using var readModified = markup.ModificationDate;
            ClassicAssert.AreEqual(2026, readModified.Year);
            using var readCreated = markup.CreationDate;
            ClassicAssert.AreEqual(2025, readCreated.Year);
        }

        [Test]
        public void TestReplyWithReviewStateRoundTrip()
        {
            using (var page = _document.GetPage(1))
            using (var note = PdfTextAnnotation.CreateFromDocument(_document))
            using (var reply = PdfTextAnnotation.CreateFromDocument(_document))
            using (var model = PdfLiteralStringObject.CreateFromDecodedString("Review"))
            using (var state = PdfLiteralStringObject.CreateFromDecodedString("Accepted")) {
                ClassicAssert.IsNull(reply.State);
                ClassicAssert.IsNull(reply.StateModel);

                note.Page = page;
                reply.InReplyTo = note;
                reply.SetReplyType(PdfAnnotationReplyType.Group);
                reply.StateModel = model;
                reply.State = state;
                page.AddAnnotation(note);
                page.AddAnnotation(reply);
            }

            using var stream = _document.SaveToMemory();
            using var file = stream.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var savedPage = document.GetPage(1);
            using var annotations = savedPage.GetAnnotations();
            using var savedNote = annotations[annotations.Count - 2];
            using var savedReply = annotations[annotations.Count - 1];

            using var notePage = savedNote.Page;
            ClassicAssert.AreEqual(GetObjectNumber(savedPage.BaseObject), GetObjectNumber(notePage.BaseObject));

            using var text = savedReply.As<PdfTextAnnotation>();
            using var target = text.InReplyTo;
            ClassicAssert.AreEqual(GetObjectNumber(savedNote.BaseObject), GetObjectNumber(target.BaseObject));
            ClassicAssert.AreEqual(PdfAnnotationReplyType.Group, text.GetReplyType());
            using var savedModel = text.StateModel;
            ClassicAssert.AreEqual("Review", savedModel.Value.StringData);
            using var savedState = text.State;
            ClassicAssert.AreEqual("Accepted", savedState.Value.StringData);
        }

        [Test]
        public void TestReplyTypeValues()
        {
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);

            annotation.SetReplyType(PdfAnnotationReplyType.Reply);
            ClassicAssert.AreEqual(PdfAnnotationReplyType.Reply, annotation.GetReplyType());
            Assert.Throws<PdfParameterValueException>(() => annotation.SetReplyType(PdfAnnotationReplyType.Undefined));

            SetName(annotation, "RT", "Unknown");
            Assert.Throws<PdfParseException>(() => annotation.GetReplyType());
        }

        [Test]
        public void TestInReplyToRejectsItself()
        {
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);

            Assert.Throws<PdfParameterValueException>(() => annotation.InReplyTo = annotation);
            ClassicAssert.IsNull(annotation.InReplyTo);
        }

        // Stamp is missing, native 2.4.0-alpha.3 does not recognize it, nor TrapNet and 3D
        [TestCase("Line")]
        [TestCase("Square")]
        [TestCase("Circle")]
        [TestCase("Polygon")]
        [TestCase("PolyLine")]
        [TestCase("Caret")]
        [TestCase("FileAttachment")]
        [TestCase("Sound")]
        [TestCase("Redact")]
        public void TestFromAnnotationAcceptsMarkupType(string subtype)
        {
            using var annotation = CreateWithSubtype(subtype);

            using var markup = PdfMarkupAnnotation.FromAnnotation(annotation);
            using var author = PdfLiteralStringObject.CreateFromDecodedString("Reviewer");
            markup.Author = author;
            using var readAuthor = markup.Author;
            ClassicAssert.AreEqual("Reviewer", readAuthor.Value.StringData);
        }

        [TestCase("Popup")]
        [TestCase("Movie")]
        [TestCase("Screen")]
        [TestCase("PrinterMark")]
        [TestCase("Watermark")]
        public void TestFromAnnotationRejectsOtherType(string subtype)
        {
            using var annotation = CreateWithSubtype(subtype);

            Assert.Throws<PdfParameterValueException>(() => PdfMarkupAnnotation.FromAnnotation(annotation));
        }

        [Test]
        [Obsolete("Covers the deprecated factories until they are removed.")]
        public void TestDeprecatedFactories()
        {
            using var rect = TestExtensions.CreateRectangle(10, 20, 300, 400);
            using var text = PdfTextAnnotation.Create(rect);
            using var highlight = PdfHighlightAnnotation.CreateFromRect(rect);
            using var underline = PdfUnderlineAnnotation.CreateFromRect(rect);
            using var squiggly = PdfSquigglyAnnotation.CreateFromRect(rect);
            using var strikeOut = PdfStrikeOutAnnotation.CreateFromRect(rect);
            using var ink = PdfInkAnnotation.CreateFromRect(rect);
            foreach (var annotation in new PdfMarkupAnnotation[] { text, highlight, underline, squiggly, strikeOut, ink }) {
                using var readRect = annotation.Rect;
                ClassicAssert.AreEqual(300, readRect.UpperRightXReal);
            }

            using var emptyHighlight = PdfHighlightAnnotation.Create();
            ClassicAssert.AreEqual(PdfAnnotationType.Highlight, emptyHighlight.GetAnnotationType());
            using var emptyUnderline = PdfUnderlineAnnotation.Create();
            ClassicAssert.AreEqual(PdfAnnotationType.Underline, emptyUnderline.GetAnnotationType());
            using var emptySquiggly = PdfSquigglyAnnotation.Create();
            ClassicAssert.AreEqual(PdfAnnotationType.Squiggly, emptySquiggly.GetAnnotationType());
            using var emptyStrikeOut = PdfStrikeOutAnnotation.Create();
            ClassicAssert.AreEqual(PdfAnnotationType.StrikeOut, emptyStrikeOut.GetAnnotationType());
            using var emptyInk = PdfInkAnnotation.Create();
            ClassicAssert.AreEqual(PdfAnnotationType.Ink, emptyInk.GetAnnotationType());

            // Not registered within the document, so nothing can refer to it
            using var reply = PdfTextAnnotation.CreateFromDocument(_document);
            Assert.Throws<PdfParameterValueException>(() => reply.InReplyTo = text);
        }

        private PdfMarkupAnnotation CreateMarkup(PdfAnnotationType type)
        {
            switch (type) {
                case PdfAnnotationType.Text:
                    return PdfTextAnnotation.CreateFromDocument(_document);
                case PdfAnnotationType.FreeText:
                    return PdfFreeTextAnnotation.CreateFromDocument(_document);
                case PdfAnnotationType.Highlight:
                    return PdfHighlightAnnotation.CreateFromDocument(_document);
                case PdfAnnotationType.Underline:
                    return PdfUnderlineAnnotation.CreateFromDocument(_document);
                case PdfAnnotationType.Squiggly:
                    return PdfSquigglyAnnotation.CreateFromDocument(_document);
                case PdfAnnotationType.StrikeOut:
                    return PdfStrikeOutAnnotation.CreateFromDocument(_document);
                case PdfAnnotationType.Ink:
                    return PdfInkAnnotation.CreateFromDocument(_document);
                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        // The collection creates the annotation from its dictionary, so it sees the changed subtype
        private PdfAnnotation CreateWithSubtype(string subtype)
        {
            using var source = PdfTextAnnotation.CreateFromDocument(_document);
            SetName(source, "Subtype", subtype);
            using var annotations = PdfPageAnnotations.Create();
            annotations.Append(source);
            return annotations.At(0);
        }

        private static void SetName(PdfAnnotation annotation, string key, string value)
        {
            using var dictionary = annotation.BaseObject;
            using var keyName = PdfNameObject.CreateFromDecodedString(key);
            using var valueName = PdfNameObject.CreateFromDecodedString(value);
            dictionary.Insert(keyName, valueName, true);
        }

        private static PdfDate CreateDate(int year)
        {
            var date = PdfDate.CreateCurrent();
            date.Year = year;
            return date;
        }

        private static UInt64 GetObjectNumber(PdfDictionaryObject dictionary)
        {
            using (dictionary) {
                return dictionary.ObjectNumber;
            }
        }
    }
}
