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
    public class PdfAnnotationTest
    {
        private const string GranizoPdf = "Granizo.pdf";

        #region TextAnnotation

        [Test]
        public void TestTextAnnotationCreate()
        {
            using var rect = PdfRectangle.Create();
            rect.LowerLeftXReal = 100;
            rect.LowerLeftYReal = 200;
            rect.UpperRightXReal = 300;
            rect.UpperRightYReal = 400;

            using var annotation = PdfTextAnnotation.Create(rect);
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Text, annotation.GetAnnotationType());
        }

        [Test]
        public void TestTextAnnotationCreateFromDocument()
        {
            using var file = PdfFile.Open(Path.Combine("Resources", GranizoPdf));
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            using (var page = document.GetPage(1))
            using (var annotation = PdfTextAnnotation.CreateFromDocument(document))
            using (var rect = TestExtensions.CreateRectangle(10, 20, 110, 120)) {
                ClassicAssert.AreEqual(PdfAnnotationType.Text, annotation.GetAnnotationType());
                using var dictionary = annotation.BaseObject;
                ClassicAssert.IsTrue(dictionary.IsIndirect);

                annotation.Rect = rect;
                annotation.ContentsText = "Test note";
                page.AddAnnotation(annotation);
            }

            using var stream = document.SaveToMemory();
            using var savedFile = stream.OpenInitialized();
            using var savedDocument = PdfDocument.OpenFile(savedFile);
            using var savedPage = savedDocument.GetPage(1);
            using var annotations = savedPage.GetAnnotations();
            using var saved = annotations[annotations.Count - 1];
            ClassicAssert.IsTrue(saved.Is<PdfTextAnnotation>());
            using var savedRect = saved.Rect;
            ClassicAssert.AreEqual(110, savedRect.UpperRightXReal);
            ClassicAssert.AreEqual("Test note", saved.ContentsText);
        }

        [Test]
        public void TestTextAnnotationSetAndGetDates()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);

            using var modDate = PdfDate.CreateCurrent();
            annotation.ModificationDate = modDate;

            using var creationDate = PdfDate.CreateCurrent();
            annotation.CreationDate = creationDate;

            using var retrievedModDate = annotation.ModificationDate;
            ClassicAssert.IsNotNull(retrievedModDate);

            using var retrievedCreationDate = annotation.CreationDate;
            ClassicAssert.IsNotNull(retrievedCreationDate);
        }

        [Test]
        public void TestTextAnnotationPageAndStateRoundTrip()
        {
            using var file = PdfFile.Open(Path.Combine("Resources", GranizoPdf));
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            using (var page = document.GetPage(2))
            using (var rect = TestExtensions.CreateRectangle(10, 20, 110, 120))
            using (var annotation = PdfTextAnnotation.Create(rect))
            using (var model = PdfLiteralStringObject.CreateFromDecodedString("Review"))
            using (var state = PdfHexadecimalStringObject.CreateFromDecodedString("Accepted")) {
                ClassicAssert.IsNull(annotation.Page);
                ClassicAssert.IsNull(annotation.State);
                ClassicAssert.IsNull(annotation.StateModel);

                annotation.Page = page;
                annotation.StateModel = model;
                annotation.State = state;
                page.AddAnnotation(annotation);
            }

            using var stream = document.SaveToMemory();
            using var savedFile = stream.OpenInitialized();
            using var savedDocument = PdfDocument.OpenFile(savedFile);
            using var savedPage = savedDocument.GetPage(2);
            using var annotations = savedPage.GetAnnotations();
            using var saved = annotations[annotations.Count - 1];

            using var annotationPage = saved.Page;
            using var annotationPageObject = annotationPage.BaseObject;
            using var savedCatalog = savedDocument.GetCatalog();
            using var savedPages = savedCatalog.GetPages();
            ClassicAssert.AreEqual(2, savedPages.FindPageIndex(annotationPageObject));

            using var text = saved.As<PdfTextAnnotation>();
            using var savedModel = text.StateModel;
            ClassicAssert.AreEqual("Review", savedModel.Value.StringData);
            using var savedState = text.State;
            ClassicAssert.AreEqual("Accepted", savedState.Value.StringData);
        }

        [Test]
        public void TestTextAnnotationPageAndStateRejectNull()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);

            Assert.Throws<ArgumentNullException>(() => annotation.Page = null);
            Assert.Throws<ArgumentNullException>(() => annotation.State = null);
            Assert.Throws<ArgumentNullException>(() => annotation.StateModel = null);
        }

        [Test]
        public void TestTextAnnotationStability()
        {
            using var rect = PdfRectangle.Create();

            for (int i = 0; i < OneTimeSetup.STABILITY_REPEAT_COUNT; ++i) {
                PdfTextAnnotation.Create(rect);
            }

            GC.Collect();
        }

        #endregion

        #region HighlightAnnotation

        [Test]
        public void TestHighlightAnnotationCreate()
        {
            using var annotation = PdfHighlightAnnotation.Create();
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Highlight, annotation.GetAnnotationType());
        }

        [Test]
        public void TestHighlightAnnotationCreateFromRect()
        {
            using var rect = PdfRectangle.Create();
            rect.LowerLeftXReal = 50;
            rect.LowerLeftYReal = 50;
            rect.UpperRightXReal = 200;
            rect.UpperRightYReal = 70;

            using var annotation = PdfHighlightAnnotation.CreateFromRect(rect);
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Highlight, annotation.GetAnnotationType());
        }

        [Test]
        public void TestHighlightAnnotationQuadPoints()
        {
            using var annotation = PdfHighlightAnnotation.Create();

            using var quadPoints = PdfArrayObject.Create();
            annotation.QuadPoints = quadPoints;

            using var retrievedQuadPoints = annotation.QuadPoints;
            ClassicAssert.IsNotNull(retrievedQuadPoints);
        }

        #endregion

        #region FreeTextAnnotation

        [Test]
        public void TestFreeTextAnnotationCreateFromDocument()
        {
            using var file = PdfFile.Open(Path.Combine("Resources", GranizoPdf));
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            using var annotation = PdfFreeTextAnnotation.CreateFromDocument(document);
            ClassicAssert.AreEqual(PdfAnnotationType.FreeText, annotation.GetAnnotationType());
            ClassicAssert.IsNull(annotation.DefaultAppearanceString);

            using var dictionary = annotation.BaseObject;
            ClassicAssert.IsTrue(dictionary.IsIndirect);
        }

        [Test]
        public void TestFreeTextAnnotationDefaultAppearance()
        {
            using var file = PdfFile.Open(Path.Combine("Resources", GranizoPdf));
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            using var annotation = PdfFreeTextAnnotation.CreateFromDocument(document);
            using var hexadecimal = PdfHexadecimalStringObject.CreateFromDecodedString("/Helv 12 Tf");
            annotation.DefaultAppearanceString = hexadecimal;

            using var da = annotation.DefaultAppearanceString;
            ClassicAssert.AreEqual(PdfStringType.Hexadecimal, da.GetStringType());
            ClassicAssert.AreEqual("/Helv 12 Tf", da.Value.StringData);

            using var literal = PdfLiteralStringObject.CreateFromDecodedString("/Cour 10 Tf");
            annotation.DefaultAppearanceString = literal;

            using var updated = annotation.DefaultAppearanceString;
            ClassicAssert.AreEqual(PdfStringType.Literal, updated.GetStringType());
            ClassicAssert.AreEqual("/Cour 10 Tf", updated.Value.StringData);
        }

        #endregion

        #region UnderlineAnnotation

        [Test]
        public void TestUnderlineAnnotationCreate()
        {
            using var annotation = PdfUnderlineAnnotation.Create();
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Underline, annotation.GetAnnotationType());
        }

        [Test]
        public void TestUnderlineAnnotationCreateFromRect()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfUnderlineAnnotation.CreateFromRect(rect);
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Underline, annotation.GetAnnotationType());
        }

        #endregion

        #region StrikeOutAnnotation

        [Test]
        public void TestStrikeOutAnnotationCreate()
        {
            using var annotation = PdfStrikeOutAnnotation.Create();
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.StrikeOut, annotation.GetAnnotationType());
        }

        [Test]
        public void TestStrikeOutAnnotationCreateFromRect()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfStrikeOutAnnotation.CreateFromRect(rect);
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.StrikeOut, annotation.GetAnnotationType());
        }

        #endregion

        #region SquigglyAnnotation

        [Test]
        public void TestSquigglyAnnotationCreate()
        {
            using var annotation = PdfSquigglyAnnotation.Create();
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Squiggly, annotation.GetAnnotationType());
        }

        [Test]
        public void TestSquigglyAnnotationCreateFromRect()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfSquigglyAnnotation.CreateFromRect(rect);
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Squiggly, annotation.GetAnnotationType());
        }

        #endregion

        #region InkAnnotation

        [Test]
        public void TestInkAnnotationCreate()
        {
            using var annotation = PdfInkAnnotation.Create();
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Ink, annotation.GetAnnotationType());
        }

        [Test]
        public void TestInkAnnotationCreateFromRect()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfInkAnnotation.CreateFromRect(rect);
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Ink, annotation.GetAnnotationType());
        }

        [Test]
        public void TestInkAnnotationInkList()
        {
            using var annotation = PdfInkAnnotation.Create();

            using var inkList = PdfArrayObject.Create();
            annotation.InkList = inkList;

            using var retrievedInkList = annotation.InkList;
            ClassicAssert.IsNotNull(retrievedInkList);
        }

        #endregion

        #region Base Annotation Properties

        [Test]
        public void TestAnnotationRectProperty()
        {
            using var rect = PdfRectangle.Create();
            rect.LowerLeftXReal = 10;
            rect.LowerLeftYReal = 20;
            rect.UpperRightXReal = 300;
            rect.UpperRightYReal = 400;

            using var annotation = PdfTextAnnotation.Create(rect);

            using var retrievedRect = annotation.Rect;
            ClassicAssert.IsNotNull(retrievedRect);
            ClassicAssert.AreEqual(10, retrievedRect.LowerLeftXReal);
            ClassicAssert.AreEqual(20, retrievedRect.LowerLeftYReal);
            ClassicAssert.AreEqual(300, retrievedRect.UpperRightXReal);
            ClassicAssert.AreEqual(400, retrievedRect.UpperRightYReal);
        }

        [Test]
        public void TestAnnotationSetRect()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);

            using var newRect = PdfRectangle.Create();
            newRect.LowerLeftXReal = 50;
            newRect.LowerLeftYReal = 60;
            newRect.UpperRightXReal = 150;
            newRect.UpperRightYReal = 160;

            annotation.Rect = newRect;

            using var retrievedRect = annotation.Rect;
            ClassicAssert.AreEqual(50, retrievedRect.LowerLeftXReal);
            ClassicAssert.AreEqual(60, retrievedRect.LowerLeftYReal);
            ClassicAssert.AreEqual(150, retrievedRect.UpperRightXReal);
            ClassicAssert.AreEqual(160, retrievedRect.UpperRightYReal);
        }

        [Test]
        public void TestAnnotationContentsMissing()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);

            ClassicAssert.IsNull(annotation.ContentsString);
            ClassicAssert.IsNull(annotation.ContentsText);
        }

        [TestCase("")]
        [TestCase("Plain note")]
        [TestCase("Caf\u00E9 \u20AC")]
        [TestCase("P\u0159\u00EDli\u0161 \u017Elu\u0165ou\u010Dk\u00FD")]
        [TestCase("\u65E5\u672C\u8A9E \U0001F600")]
        public void TestAnnotationContentsText(string text)
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);
            annotation.ContentsText = text;
            ClassicAssert.AreEqual(text, annotation.ContentsText);

            // Both properties read the same entry
            using var contents = annotation.ContentsString;
            ClassicAssert.AreEqual(PdfStringType.Literal, contents.GetStringType());
            ClassicAssert.AreEqual(text, contents.TextValue);
        }

        [Test]
        public void TestAnnotationContentsTextReadsHexadecimalString()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);
            using var contents = PdfHexadecimalStringObject.CreateFromText("\u017Elu\u0165ou\u010Dk\u00FD");
            annotation.ContentsString = contents;

            ClassicAssert.AreEqual("\u017Elu\u0165ou\u010Dk\u00FD", annotation.ContentsText);
        }

        [Test]
        public void TestAnnotationContentsTextRejectsNull()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);
            annotation.ContentsText = "Kept";

            Assert.Throws<ArgumentNullException>(() => annotation.ContentsText = null);
            ClassicAssert.AreEqual("Kept", annotation.ContentsText);
        }

        [Test]
        public void TestAnnotationHexadecimalContents()
        {
            using var rect = PdfRectangle.Create();
            using var contents = PdfHexadecimalStringObject.CreateFromDecodedString("Hex note");
            using var annotation = PdfTextAnnotation.Create(rect);
            annotation.ContentsString = contents;

            using var retrievedContents = annotation.ContentsString;
            ClassicAssert.AreEqual(PdfStringType.Hexadecimal, retrievedContents.GetStringType());
            ClassicAssert.AreEqual("Hex note", retrievedContents.Value.StringData);
        }

        [Test]
        public void TestAnnotationSetContents()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);

            using var contents = PdfLiteralStringObject.CreateFromDecodedString("New contents");
            annotation.ContentsString = contents;

            using var retrievedContents = annotation.ContentsString;
            ClassicAssert.IsNotNull(retrievedContents);
            ClassicAssert.AreEqual("New contents", retrievedContents.Value.StringData);
        }

        [Test]
        [Obsolete("Covers the deprecated literal string accessors until they are removed.")]
        public void TestDeprecatedLiteralStringAccessors()
        {
            using var rect = PdfRectangle.Create();
            using var contents = PdfLiteralStringObject.CreateFromDecodedString("Literal note");
            using var defaultAppearance = PdfLiteralStringObject.CreateFromDecodedString("/Helv 12 Tf");

            using var textAnnotation = PdfTextAnnotation.CreateWithContents(rect, contents);
            using var textContents = textAnnotation.Contents;
            ClassicAssert.AreEqual("Literal note", textContents.Value.StringData);

            using var replacement = PdfLiteralStringObject.CreateFromDecodedString("Replaced");
            textAnnotation.Contents = replacement;
            using var replacedContents = textAnnotation.Contents;
            ClassicAssert.AreEqual("Replaced", replacedContents.Value.StringData);

            using var freeText = PdfFreeTextAnnotation.Create(rect, contents, defaultAppearance);
            using var da = freeText.DefaultAppearance;
            ClassicAssert.AreEqual("/Helv 12 Tf", da.Value.StringData);

            // The deprecated accessors keep failing on a hexadecimal string
            using var hexContents = PdfHexadecimalStringObject.CreateFromDecodedString("Hex note");
            textAnnotation.ContentsString = hexContents;
            Assert.Throws<PdfConversionException>(() => _ = textAnnotation.Contents);
        }

        [Test]
        public void TestAnnotationColorProperty()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);

            using var color = PdfColor.CreateRGB(1.0, 0.0, 0.0);
            annotation.Color = color;

            using var retrievedColor = annotation.Color;
            ClassicAssert.IsNotNull(retrievedColor);
            ClassicAssert.AreEqual(PdfColorSpaceType.DeviceRGB, retrievedColor.ColorSpace);
            ClassicAssert.AreEqual(1.0, retrievedColor.Red, 0.001);
            ClassicAssert.AreEqual(0.0, retrievedColor.Green, 0.001);
            ClassicAssert.AreEqual(0.0, retrievedColor.Blue, 0.001);
        }

        [Test]
        public void TestAnnotationFlagsProperty()
        {
            using var rect = PdfRectangle.Create();
            using var annotation = PdfTextAnnotation.Create(rect);

            annotation.Flags = PdfAnnotationFlags.Print | PdfAnnotationFlags.Locked;

            var flags = annotation.Flags;
            ClassicAssert.IsTrue(flags.HasFlag(PdfAnnotationFlags.Print));
            ClassicAssert.IsTrue(flags.HasFlag(PdfAnnotationFlags.Locked));
            ClassicAssert.IsFalse(flags.HasFlag(PdfAnnotationFlags.Hidden));
        }

        #endregion

        #region PageAnnotations Collection

        [Test]
        public void TestPageAnnotationsCreate()
        {
            using var annotations = PdfPageAnnotations.Create();
            ClassicAssert.IsNotNull(annotations);
            ClassicAssert.AreEqual(0UL, annotations.GetSize());
        }

        [Test]
        public void TestPageAnnotationsAppendAndSize()
        {
            using var annotations = PdfPageAnnotations.Create();

            using var rect = PdfRectangle.Create();
            using var textAnnotation = PdfTextAnnotation.Create(rect);
            annotations.Append(textAnnotation);

            ClassicAssert.AreEqual(1UL, annotations.GetSize());
        }

        [Test]
        public void TestPageAnnotationsAppendMultiple()
        {
            using var annotations = PdfPageAnnotations.Create();
            using var rect = PdfRectangle.Create();

            using var text = PdfTextAnnotation.Create(rect);
            annotations.Append(text);

            using var highlight = PdfHighlightAnnotation.Create();
            annotations.Append(highlight);

            using var ink = PdfInkAnnotation.Create();
            annotations.Append(ink);

            ClassicAssert.AreEqual(3UL, annotations.GetSize());
        }

        [Test]
        public void TestPageAnnotationsRemove()
        {
            using var annotations = PdfPageAnnotations.Create();
            using var rect = PdfRectangle.Create();

            using var text = PdfTextAnnotation.Create(rect);
            annotations.Append(text);

            using var highlight = PdfHighlightAnnotation.Create();
            annotations.Append(highlight);

            ClassicAssert.AreEqual(2UL, annotations.GetSize());

            annotations.Remove(0);
            ClassicAssert.AreEqual(1UL, annotations.GetSize());
        }

        [Test]
        public void TestPageAnnotationsAtReturnsCorrectType()
        {
            using var annotations = PdfPageAnnotations.Create();
            using var rect = PdfRectangle.Create();

            using var text = PdfTextAnnotation.Create(rect);
            annotations.Append(text);

            using var annotation = annotations.At(0);
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Text, annotation.GetAnnotationType());
        }

        #endregion

        #region Annotation Extensions

        [Test]
        public void TestUpgradeTextAnnotation()
        {
            using var rect = PdfRectangle.Create();
            using var textAnnotation = PdfTextAnnotation.Create(rect);

            using var annotations = PdfPageAnnotations.Create();
            annotations.Append(textAnnotation);

            using var baseAnnotation = annotations.At(0);
            using var upgraded = baseAnnotation.Upgrade();

            ClassicAssert.IsInstanceOf<PdfTextAnnotation>(upgraded);
        }

        [Test]
        public void TestUpgradeHighlightAnnotation()
        {
            using var highlightAnnotation = PdfHighlightAnnotation.Create();

            using var annotations = PdfPageAnnotations.Create();
            annotations.Append(highlightAnnotation);

            using var baseAnnotation = annotations.At(0);
            using var upgraded = baseAnnotation.Upgrade();

            ClassicAssert.IsInstanceOf<PdfHighlightAnnotation>(upgraded);
        }

        [Test]
        public void TestIsAnnotationType()
        {
            using var rect = PdfRectangle.Create();
            using var textAnnotation = PdfTextAnnotation.Create(rect);

            using var annotations = PdfPageAnnotations.Create();
            annotations.Append(textAnnotation);

            using var baseAnnotation = annotations.At(0);
            ClassicAssert.IsTrue(baseAnnotation.Is<PdfTextAnnotation>());
            ClassicAssert.IsFalse(baseAnnotation.Is<PdfHighlightAnnotation>());
        }

        [Test]
        public void TestAsAnnotationType()
        {
            using var rect = PdfRectangle.Create();
            using var textAnnotation = PdfTextAnnotation.Create(rect);

            using var annotations = PdfPageAnnotations.Create();
            annotations.Append(textAnnotation);

            using var baseAnnotation = annotations.At(0);

            using var asText = baseAnnotation.As<PdfTextAnnotation>();
            ClassicAssert.IsNotNull(asText);

            using var asHighlight = baseAnnotation.As<PdfHighlightAnnotation>();
            ClassicAssert.IsNull(asHighlight);
        }

        [Test]
        public void TestUpgradeAllSupportedTypes()
        {
            using var file = PdfFile.Open(Path.Combine("Resources", GranizoPdf));
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            using var annotations = PdfPageAnnotations.Create();
            using var rect = PdfRectangle.Create();

            using var text = PdfTextAnnotation.Create(rect);
            annotations.Append(text);

            using var highlight = PdfHighlightAnnotation.Create();
            annotations.Append(highlight);

            using var freeText = PdfFreeTextAnnotation.CreateFromDocument(document);
            annotations.Append(freeText);

            using var underline = PdfUnderlineAnnotation.Create();
            annotations.Append(underline);

            using var strikeOut = PdfStrikeOutAnnotation.Create();
            annotations.Append(strikeOut);

            using var squiggly = PdfSquigglyAnnotation.Create();
            annotations.Append(squiggly);

            using var ink = PdfInkAnnotation.Create();
            annotations.Append(ink);

            ClassicAssert.AreEqual(7UL, annotations.GetSize());

            Type[] expectedTypes = {
                typeof(PdfTextAnnotation),
                typeof(PdfHighlightAnnotation),
                typeof(PdfFreeTextAnnotation),
                typeof(PdfUnderlineAnnotation),
                typeof(PdfStrikeOutAnnotation),
                typeof(PdfSquigglyAnnotation),
                typeof(PdfInkAnnotation),
            };

            for (ulong i = 0; i < annotations.GetSize(); i++) {
                using var baseAnnotation = annotations.At(i);
                using var upgraded = baseAnnotation.Upgrade();
                ClassicAssert.IsInstanceOf(expectedTypes[i], upgraded,
                    $"Annotation at index {i} should be {expectedTypes[i].Name}");
            }
        }

        #endregion

        #region Reading Annotations from Existing PDF

        [Test]
        public void TestReadLinkAnnotationBaseProperties()
        {
            string sourceFile = Path.Combine("Resources", GranizoPdf);

            using var sourceStream = PdfInputOutputStream.CreateFromFile(sourceFile);
            using var file = PdfFile.OpenStream(sourceStream, "sourceStream");
            file.Initialize();

            using PdfDocument document = PdfDocument.OpenFile(file);
            using PdfCatalog catalog = document.GetCatalog();
            using PdfPageTree tree = catalog.GetPages();

            using var pageObject = tree.GetPage(3);
            using var annotations = pageObject.GetAnnotations();

            ulong count = annotations.GetSize();
            ClassicAssert.Greater(count, 0UL);

            // Find first link annotation and check its rect
            for (ulong i = 0; i < count; i++) {
                using var annotation = annotations.At(i);
                if (annotation.GetAnnotationType() == PdfAnnotationType.Link) {
                    using var rect = annotation.Rect;
                    ClassicAssert.IsNotNull(rect);
                    // Rect should have non-zero dimensions for visible annotations
                    ClassicAssert.AreNotEqual(rect.LowerLeftXReal, rect.UpperRightXReal);
                    ClassicAssert.AreNotEqual(rect.LowerLeftYReal, rect.UpperRightYReal);
                    return;
                }
            }

            Assert.Fail("Expected at least one link annotation on page 3");
        }

        [Test]
        public void TestUpgradeLinkAnnotationFromDocument()
        {
            string sourceFile = Path.Combine("Resources", GranizoPdf);

            using var sourceStream = PdfInputOutputStream.CreateFromFile(sourceFile);
            using var file = PdfFile.OpenStream(sourceStream, "sourceStream");
            file.Initialize();

            using PdfDocument document = PdfDocument.OpenFile(file);
            using PdfCatalog catalog = document.GetCatalog();
            using PdfPageTree tree = catalog.GetPages();

            using var pageObject = tree.GetPage(3);
            using var annotations = pageObject.GetAnnotations();

            ulong count = annotations.GetSize();
            for (ulong i = 0; i < count; i++) {
                using var annotation = annotations.At(i);
                if (annotation.GetAnnotationType() == PdfAnnotationType.Link) {
                    ClassicAssert.IsTrue(annotation.Is<PdfLinkAnnotation>());
                    ClassicAssert.IsFalse(annotation.Is<PdfTextAnnotation>());

                    using var upgraded = annotation.As<PdfLinkAnnotation>();
                    ClassicAssert.IsNotNull(upgraded);
                    return;
                }
            }

            Assert.Fail("Expected at least one link annotation on page 3");
        }

        #endregion

        #region PageAnnotations

        [Test]
        public void TestPageAnnotationsReadOnlyList()
        {
            using var annotations = PdfPageAnnotations.Create();
            using var rect = PdfRectangle.Create();

            using var text = PdfTextAnnotation.Create(rect);
            annotations.Append(text);
            using var highlight = PdfHighlightAnnotation.Create();
            annotations.Append(highlight);

            ClassicAssert.AreEqual(2, annotations.Count);

            using var first = annotations[0];
            ClassicAssert.AreEqual(PdfAnnotationType.Text, first.GetAnnotationType());
            using var second = annotations[1];
            ClassicAssert.AreEqual(PdfAnnotationType.Highlight, second.GetAnnotationType());

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = annotations[2]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = annotations[-1]);
        }

        [Test]
        public void TestPageAnnotationsEnumeration()
        {
            using var annotations = PdfPageAnnotations.Create();
            using var rect = PdfRectangle.Create();

            using var text = PdfTextAnnotation.Create(rect);
            annotations.Append(text);
            using var highlight = PdfHighlightAnnotation.Create();
            annotations.Append(highlight);

            var types = new System.Collections.Generic.List<PdfAnnotationType>();
            foreach (var annotation in annotations) {
                using (annotation) {
                    types.Add(annotation.GetAnnotationType());
                }
            }

            CollectionAssert.AreEqual(new[] { PdfAnnotationType.Text, PdfAnnotationType.Highlight }, types);
        }

        #endregion

        #region Annotation Flags Enum

        [Test]
        public void TestAnnotationFlagsEnumValues()
        {
            ClassicAssert.AreEqual(0, (int)PdfAnnotationFlags.None);
            ClassicAssert.AreEqual(1, (int)PdfAnnotationFlags.Invisible);
            ClassicAssert.AreEqual(2, (int)PdfAnnotationFlags.Hidden);
            ClassicAssert.AreEqual(4, (int)PdfAnnotationFlags.Print);
            ClassicAssert.AreEqual(8, (int)PdfAnnotationFlags.NoZoom);
            ClassicAssert.AreEqual(16, (int)PdfAnnotationFlags.NoRotate);
            ClassicAssert.AreEqual(32, (int)PdfAnnotationFlags.NoView);
            ClassicAssert.AreEqual(64, (int)PdfAnnotationFlags.ReadOnly);
            ClassicAssert.AreEqual(128, (int)PdfAnnotationFlags.Locked);
            ClassicAssert.AreEqual(256, (int)PdfAnnotationFlags.ToggleNoView);
            ClassicAssert.AreEqual(512, (int)PdfAnnotationFlags.LockedContents);
        }

        [Test]
        public void TestAnnotationFlagsCombination()
        {
            var combined = PdfAnnotationFlags.Print | PdfAnnotationFlags.ReadOnly | PdfAnnotationFlags.Locked;
            ClassicAssert.AreEqual(4 + 64 + 128, (int)combined);
            ClassicAssert.IsTrue(combined.HasFlag(PdfAnnotationFlags.Print));
            ClassicAssert.IsTrue(combined.HasFlag(PdfAnnotationFlags.ReadOnly));
            ClassicAssert.IsTrue(combined.HasFlag(PdfAnnotationFlags.Locked));
            ClassicAssert.IsFalse(combined.HasFlag(PdfAnnotationFlags.Hidden));
        }

        #endregion
    }
}
