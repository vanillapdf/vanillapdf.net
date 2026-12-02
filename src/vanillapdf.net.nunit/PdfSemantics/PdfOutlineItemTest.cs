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
    }
}
