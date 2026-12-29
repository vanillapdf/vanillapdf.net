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

        #region TextAnnotation

        [Test]
        public void TestTextAnnotationCreateWithContents()
        {
            using var contents = PdfLiteralStringObject.CreateFromDecodedString("Test note");
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);
            annotation.ContentsString = contents;
            ClassicAssert.IsNotNull(annotation);
            ClassicAssert.AreEqual(PdfAnnotationType.Text, annotation.GetAnnotationType());

            using var retrievedContents = annotation.ContentsString;
            ClassicAssert.AreEqual("Test note", retrievedContents.Value.StringData);
        }

        [Test]
        public void TestTextAnnotationStability()
        {
            for (int i = 0; i < OneTimeSetup.STABILITY_REPEAT_COUNT; ++i) {
                PdfTextAnnotation.CreateFromDocument(_document);
            }

            GC.Collect();
        }

        #endregion

        #region HighlightAnnotation

        [Test]
        public void TestHighlightAnnotationQuadPoints()
        {
            using var annotation = PdfHighlightAnnotation.CreateFromDocument(_document);

            using var quadPoints = PdfArrayObject.Create();
            annotation.QuadPoints = quadPoints;

            using var retrievedQuadPoints = annotation.QuadPoints;
            ClassicAssert.IsNotNull(retrievedQuadPoints);
        }

        #endregion

        #region FreeTextAnnotation

        [Test]
        public void TestFreeTextAnnotationDefaultAppearance()
        {
            using var contents = PdfLiteralStringObject.CreateFromDecodedString("Text");
            using var defaultAppearance = PdfLiteralStringObject.CreateFromDecodedString("/Helv 12 Tf");

            using var annotation = PdfFreeTextAnnotation.CreateFromDocument(_document);
            annotation.ContentsString = contents;
            annotation.DefaultAppearanceString = defaultAppearance;

            using var da = annotation.DefaultAppearanceString;
            ClassicAssert.IsNotNull(da);
            ClassicAssert.AreEqual("/Helv 12 Tf", da.Value.StringData);
        }

        [Test]
        public void TestFreeTextAnnotationHexadecimalDefaultAppearance()
        {
            using var contents = PdfHexadecimalStringObject.CreateFromDecodedString("Text");
            using var defaultAppearance = PdfHexadecimalStringObject.CreateFromDecodedString("/Helv 12 Tf");

            using var annotation = PdfFreeTextAnnotation.CreateFromDocument(_document);
            annotation.ContentsString = contents;
            annotation.DefaultAppearanceString = defaultAppearance;

            using var da = annotation.DefaultAppearanceString;
            ClassicAssert.AreEqual(PdfStringType.Hexadecimal, da.GetStringType());
            ClassicAssert.AreEqual("/Helv 12 Tf", da.Value.StringData);

            using var replacement = PdfLiteralStringObject.CreateFromDecodedString("/Cour 10 Tf");
            annotation.DefaultAppearanceString = replacement;

            using var updated = annotation.DefaultAppearanceString;
            ClassicAssert.AreEqual(PdfStringType.Literal, updated.GetStringType());
            ClassicAssert.AreEqual("/Cour 10 Tf", updated.Value.StringData);
        }

        #endregion

        #region InkAnnotation

        [Test]
        public void TestInkAnnotationInkList()
        {
            using var annotation = PdfInkAnnotation.CreateFromDocument(_document);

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

            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);
            annotation.Rect = rect;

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
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);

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
        public void TestAnnotationContentsProperty()
        {
            using var contents = PdfLiteralStringObject.CreateFromDecodedString("Hello World");
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);
            annotation.ContentsString = contents;

            using var retrievedContents = annotation.ContentsString;
            ClassicAssert.IsNotNull(retrievedContents);
            ClassicAssert.AreEqual("Hello World", retrievedContents.Value.StringData);
        }

        [Test]
        public void TestAnnotationContentsMissing()
        {
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);

            ClassicAssert.IsNull(annotation.ContentsString);
        }

        [Test]
        public void TestAnnotationHexadecimalContents()
        {
            using var contents = PdfHexadecimalStringObject.CreateFromDecodedString("Hex note");
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);
            annotation.ContentsString = contents;

            using var retrievedContents = annotation.ContentsString;
            ClassicAssert.AreEqual(PdfStringType.Hexadecimal, retrievedContents.GetStringType());
            ClassicAssert.AreEqual("Hex note", retrievedContents.Value.StringData);
        }

        [Test]
        public void TestAnnotationSetContents()
        {
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);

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
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);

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
            using var annotation = PdfTextAnnotation.CreateFromDocument(_document);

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

            using var textAnnotation = PdfTextAnnotation.CreateFromDocument(_document);
            annotations.Append(textAnnotation);

            ClassicAssert.AreEqual(1UL, annotations.GetSize());
        }

        [Test]
        public void TestPageAnnotationsAppendMultiple()
        {
            using var annotations = PdfPageAnnotations.Create();
            using var text = PdfTextAnnotation.CreateFromDocument(_document);
            annotations.Append(text);

            using var highlight = PdfHighlightAnnotation.CreateFromDocument(_document);
            annotations.Append(highlight);

            using var ink = PdfInkAnnotation.CreateFromDocument(_document);
            annotations.Append(ink);

            ClassicAssert.AreEqual(3UL, annotations.GetSize());
        }

        [Test]
        public void TestPageAnnotationsRemove()
        {
            using var annotations = PdfPageAnnotations.Create();
            using var text = PdfTextAnnotation.CreateFromDocument(_document);
            annotations.Append(text);

            using var highlight = PdfHighlightAnnotation.CreateFromDocument(_document);
            annotations.Append(highlight);

            ClassicAssert.AreEqual(2UL, annotations.GetSize());

            annotations.Remove(0);
            ClassicAssert.AreEqual(1UL, annotations.GetSize());
        }

        [Test]
        public void TestPageAnnotationsAtReturnsCorrectType()
        {
            using var annotations = PdfPageAnnotations.Create();
            using var text = PdfTextAnnotation.CreateFromDocument(_document);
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
            using var textAnnotation = PdfTextAnnotation.CreateFromDocument(_document);

            using var annotations = PdfPageAnnotations.Create();
            annotations.Append(textAnnotation);

            using var baseAnnotation = annotations.At(0);
            using var upgraded = baseAnnotation.Upgrade();

            ClassicAssert.IsInstanceOf<PdfTextAnnotation>(upgraded);
        }

        [Test]
        public void TestUpgradeHighlightAnnotation()
        {
            using var highlightAnnotation = PdfHighlightAnnotation.CreateFromDocument(_document);

            using var annotations = PdfPageAnnotations.Create();
            annotations.Append(highlightAnnotation);

            using var baseAnnotation = annotations.At(0);
            using var upgraded = baseAnnotation.Upgrade();

            ClassicAssert.IsInstanceOf<PdfHighlightAnnotation>(upgraded);
        }

        [Test]
        public void TestIsAnnotationType()
        {
            using var textAnnotation = PdfTextAnnotation.CreateFromDocument(_document);

            using var annotations = PdfPageAnnotations.Create();
            annotations.Append(textAnnotation);

            using var baseAnnotation = annotations.At(0);
            ClassicAssert.IsTrue(baseAnnotation.Is<PdfTextAnnotation>());
            ClassicAssert.IsFalse(baseAnnotation.Is<PdfHighlightAnnotation>());
        }

        [Test]
        public void TestAsAnnotationType()
        {
            using var textAnnotation = PdfTextAnnotation.CreateFromDocument(_document);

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
            using var annotations = PdfPageAnnotations.Create();
            using var text = PdfTextAnnotation.CreateFromDocument(_document);
            annotations.Append(text);

            using var highlight = PdfHighlightAnnotation.CreateFromDocument(_document);
            annotations.Append(highlight);

            using var contents = PdfLiteralStringObject.CreateFromDecodedString("Text");
            using var da = PdfLiteralStringObject.CreateFromDecodedString("/Helv 12 Tf");
            using var freeText = PdfFreeTextAnnotation.CreateFromDocument(_document);
            freeText.ContentsString = contents;
            freeText.DefaultAppearanceString = da;
            annotations.Append(freeText);

            using var underline = PdfUnderlineAnnotation.CreateFromDocument(_document);
            annotations.Append(underline);

            using var strikeOut = PdfStrikeOutAnnotation.CreateFromDocument(_document);
            annotations.Append(strikeOut);

            using var squiggly = PdfSquigglyAnnotation.CreateFromDocument(_document);
            annotations.Append(squiggly);

            using var ink = PdfInkAnnotation.CreateFromDocument(_document);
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
            using var text = PdfTextAnnotation.CreateFromDocument(_document);
            annotations.Append(text);
            using var highlight = PdfHighlightAnnotation.CreateFromDocument(_document);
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
            using var text = PdfTextAnnotation.CreateFromDocument(_document);
            annotations.Append(text);
            using var highlight = PdfHighlightAnnotation.CreateFromDocument(_document);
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
