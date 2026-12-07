using NUnit.Framework;
using NUnit.Framework.Legacy;
using System.IO;
using System.Linq;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;

namespace vanillapdf.net.nunit.PdfSemantics
{
    [TestFixture]
    public class PdfOutlineItemTest
    {
        // Every outline item in this file navigates through a /GoTo action, none through /Dest.
        private static readonly string SourcePath = Path.Combine("Resources", "20131231103232738561744.pdf");

        [Test]
        public void TestItemWithGoToAction()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            using var outline = catalog.GetOutlines();
            using var item = outline.First;

            using var title = item.Title;
            ClassicAssert.AreEqual("DOWNLOADING PDF FILES", title.Value.StringData);
            ClassicAssert.IsNull(item.Destination);

            using var action = item.Action;
            ClassicAssert.IsNotNull(action);
            ClassicAssert.AreEqual(PdfActionType.GoTo, action.ActionType);

            using var goTo = PdfGoToAction.FromAction(action);
            using var destination = goTo.Destination;
            ClassicAssert.IsNotNull(destination);
        }

        [Test]
        public void TestItemWithoutFlags()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            using var outline = catalog.GetOutlines();
            using var item = outline.First;

            ClassicAssert.IsNull(item.Flags);
        }

        [TestCase(0, false, false)]
        [TestCase(1, true, false)]
        [TestCase(2, false, true)]
        [TestCase(3, true, true)]
        public void TestItemFlags(int value, bool italic, bool bold)
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            using var outline = catalog.GetOutlines();
            using var item = outline.First;

            // The semantic outline API is read-only, so /F is written into the item's dictionary
            // reached through the syntax layer: trailer /Root -> /Outlines -> /First
            using var chain = file.XrefChain;
            using var xref = chain.First();
            using var trailer = xref.GetTrailerDictionary();
            using var root = trailer.FindAs<PdfDictionaryObject>("Root");
            using var outlines = root.FindAs<PdfDictionaryObject>("Outlines");
            using var first = outlines.FindAs<PdfDictionaryObject>("First");
            using var flagsValue = PdfIntegerObject.Create();
            flagsValue.IntegerValue = value;
            first.Insert("F", flagsValue);

            using var flags = item.Flags;
            ClassicAssert.IsNotNull(flags);
            ClassicAssert.AreEqual(italic, flags.IsItalic);
            ClassicAssert.AreEqual(bold, flags.IsBold);
        }

        [Test]
        public void TestItemWithoutColor()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            using var outline = catalog.GetOutlines();
            using var item = outline.First;

            ClassicAssert.IsNull(item.Color);
        }

        [Test]
        public void TestItemColor()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            using var outline = catalog.GetOutlines();
            using var item = outline.First;

            // /C holds real numbers, which the native library read as integers before 2.4.0-alpha.2
            using var chain = file.XrefChain;
            using var xref = chain.First();
            using var trailer = xref.GetTrailerDictionary();
            using var root = trailer.FindAs<PdfDictionaryObject>("Root");
            using var outlines = root.FindAs<PdfDictionaryObject>("Outlines");
            using var first = outlines.FindAs<PdfDictionaryObject>("First");
            using var components = PdfArrayObject.Create();
            using var red = PdfRealObject.Create();
            red.Value = 0.25;
            components.Append(red);
            using var green = PdfRealObject.Create();
            green.Value = 0.5;
            components.Append(green);
            using var blue = PdfRealObject.Create();
            blue.Value = 1.0;
            components.Append(blue);
            first.Insert("C", components);

            using var color = item.Color;
            ClassicAssert.IsNotNull(color);
            ClassicAssert.AreEqual(0.25, color.Red);
            ClassicAssert.AreEqual(0.5, color.Green);
            ClassicAssert.AreEqual(1.0, color.Blue);

            color.Red = 0.75;
            using var updated = item.Color;
            ClassicAssert.AreEqual(0.75, updated.Red);
        }

        [Test]
        public void TestTopLevelItemParentIsOutline()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            using var outline = catalog.GetOutlines();
            using var item = outline.First;

            using var parent = item.Parent;
            ClassicAssert.IsNotNull(parent);
            ClassicAssert.AreEqual(PdfOutlineType.Outline, parent.GetOutlineType());
        }

        [Test]
        public void TestNestedItemParentIsOutlineItem()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            using var outline = catalog.GetOutlines();
            using var item = outline.First;
            using var child = item.First;
            ClassicAssert.IsNotNull(child, "The first outline item is expected to have children");

            using var parent = child.Parent;
            ClassicAssert.IsNotNull(parent);
            ClassicAssert.AreEqual(PdfOutlineType.Item, parent.GetOutlineType());

            using var parentItem = PdfOutlineItem.FromOutlineBase(parent);
            using var parentTitle = parentItem.Title;
            using var itemTitle = item.Title;
            ClassicAssert.AreEqual(itemTitle.Value.StringData, parentTitle.Value.StringData);
        }
    }
}
