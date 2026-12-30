using NUnit.Framework;
using NUnit.Framework.Legacy;
using System.Text;
using vanillapdf.net.PdfContents;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.nunit.PdfContents
{
    /// <summary>
    /// BeginText and EndText operations, which the parser returns for malformed text objects.
    /// </summary>
    [TestFixture]
    public class PdfContentOperationUpgradeTest
    {
        private UpgradePolicy _originalPolicy;

        [SetUp]
        public void SetUp()
        {
            // Full upgrades operations returned from the instruction collection too
            _originalPolicy = LibraryInstance.UpgradePolicy;
            LibraryInstance.UpgradePolicy = UpgradePolicy.Full;
        }

        [TearDown]
        public void TearDown()
        {
            LibraryInstance.UpgradePolicy = _originalPolicy;
        }

        [Test]
        public void GetOperationAt_NestedBeginText_ReturnsBeginTextOperation()
        {
            // Malformed: a second BT before the first text object is closed
            using var instructions = ParseInstructions("BT /F1 12 Tf (I) Tj BT ET\n");

            ClassicAssert.AreEqual(1, instructions.GetInstructionsSize());

            using var instruction = instructions.At(0);
            ClassicAssert.IsInstanceOf<PdfContentObjectText>(instruction);

            var textObject = (PdfContentObjectText)instruction;
            ClassicAssert.AreEqual(3, textObject.GetOperationsSize());

            using var font = textObject.GetOperationAt(0);
            ClassicAssert.IsInstanceOf<PdfContentOperationTextFont>(font);

            using var show = textObject.GetOperationAt(1);
            ClassicAssert.IsInstanceOf<PdfContentOperationTextShow>(show);

            using var nested = textObject.GetOperationAt(2);
            ClassicAssert.IsInstanceOf<PdfContentOperationBeginText>(nested);
        }

        [Test]
        public void InstructionAt_StrayEndText_ReturnsEndTextOperation()
        {
            // Malformed: ET without a matching BT
            using var instructions = ParseInstructions("ET\n");

            ClassicAssert.AreEqual(1, instructions.GetInstructionsSize());

            using var instruction = instructions.At(0);
            ClassicAssert.IsInstanceOf<PdfContentOperationEndText>(instruction);
        }

        [Test]
        public void Create_ReportsOperationType()
        {
            using var beginText = PdfContentOperationBeginText.Create();
            ClassicAssert.AreEqual(PdfContentOperationType.BeginText, beginText.GetOperationType());

            using var endText = PdfContentOperationEndText.Create();
            ClassicAssert.AreEqual(PdfContentOperationType.EndText, endText.GetOperationType());
        }

        private static PdfContentInstructionCollection ParseInstructions(string content)
        {
            using var fileStream = PdfInputOutputStream.CreateFromMemory();
            using var file = PdfFile.CreateStream(fileStream, "contentStream");
            using var buffer = PdfBuffer.CreateFromData(Encoding.ASCII.GetBytes(content));
            using var inputStream = PdfInputStream.CreateFromBuffer(buffer);
            using var parser = PdfContentParser.Create(file, inputStream);
            return parser.ReadInstructionCollection();
        }
    }
}
