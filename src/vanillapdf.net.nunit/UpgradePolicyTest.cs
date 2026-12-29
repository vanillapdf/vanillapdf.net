using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using vanillapdf.net.PdfContents;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.Utils;

namespace vanillapdf.net.nunit
{
    /// <summary>
    /// Tests that each UpgradePolicy level produces the expected object types
    /// from accessor methods in the syntax and content layers.
    /// </summary>
    [TestFixture]
    public class UpgradePolicyTest
    {
        private PdfFile _file;
        private PdfDocument _document;
        private PdfContentInstructionCollection _instructions;
        private PdfContentObjectText _textObject;
        private ulong _instructionCount;
        private ulong _operationCount;
        private UpgradePolicy _originalPolicy;

        [OneTimeSetUp]
        public void OneTimeSetup()
        {
            _originalPolicy = LibraryInstance.UpgradePolicy;

            var pdfPath = Path.Combine(
                TestContext.CurrentContext.TestDirectory,
                "Resources", "19005-1_FAQ.PDF");

            _file = PdfFile.Open(pdfPath);
            _file.Initialize();
            _document = PdfDocument.OpenFile(_file);

            // Temporarily use Full to discover text objects
            LibraryInstance.UpgradePolicy = UpgradePolicy.Full;

            using var catalog = _document.GetCatalog();
            using var tree = catalog.GetPages();
            using var page = tree.GetPage(1);
            using var contents = page.GetContents();
            _instructions = contents.GetInstructionCollection();
            _instructionCount = _instructions.GetInstructionsSize();

            for (ulong i = 0; i < _instructionCount; i++) {
                using var instruction = _instructions.At(i);
                if (instruction is PdfContentObject contentObject
                    && contentObject.GetObjectType() == PdfContentObjectType.Text) {
                    _textObject = PdfContentObjectText.FromContentObject(contentObject);
                    _operationCount = _textObject.GetOperationsSize();
                    break;
                }
            }

            LibraryInstance.UpgradePolicy = _originalPolicy;
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            _textObject?.Dispose();
            _instructions?.Dispose();
            _document?.Dispose();
            _file?.Dispose();
            LibraryInstance.UpgradePolicy = _originalPolicy;
        }

        [TearDown]
        public void RestorePolicy()
        {
            LibraryInstance.UpgradePolicy = _originalPolicy;
        }

        #region Dictionary accessor

        [TestCase(UpgradePolicy.None, typeof(PdfObject))]
        [TestCase(UpgradePolicy.ResolveOnly, typeof(PdfObject))]
        [TestCase(UpgradePolicy.Single, typeof(PdfStringObject))]
        [TestCase(UpgradePolicy.Full, typeof(PdfLiteralStringObject))]
        public void DictionaryFind_StringValue_ReturnsExpectedType(UpgradePolicy policy, Type expectedType)
        {
            using var dict = PdfDictionaryObject.Create();
            using var key = PdfNameObject.CreateFromDecodedString("Key");
            using var str = PdfLiteralStringObject.CreateFromDecodedString("value");
            dict.Insert(key, str);

            LibraryInstance.UpgradePolicy = policy;
            using var found = dict.Find(key);
            ClassicAssert.AreEqual(expectedType, found.GetType());
        }

        #endregion

        #region Array accessor

        [TestCase(UpgradePolicy.None, typeof(PdfObject))]
        [TestCase(UpgradePolicy.ResolveOnly, typeof(PdfObject))]
        [TestCase(UpgradePolicy.Single, typeof(PdfStringObject))]
        [TestCase(UpgradePolicy.Full, typeof(PdfLiteralStringObject))]
        public void ArrayGetValue_StringValue_ReturnsExpectedType(UpgradePolicy policy, Type expectedType)
        {
            using var arr = PdfArrayObject.Create();
            using var str = PdfLiteralStringObject.CreateFromDecodedString("value");
            arr.Append(str);

            LibraryInstance.UpgradePolicy = policy;
            using var found = arr.GetValue(0);
            ClassicAssert.AreEqual(expectedType, found.GetType());
        }

        #endregion

        #region Reference chain

        [Test]
        public void Resolve_ReferenceChain_ReturnsFinalObject()
        {
            using var reference = CreateReferenceChain(2, 42);

            using var resolved = PdfObject.Resolve(reference);
            AssertInteger(42, resolved);

            // The object passed in still belongs to the caller
            ClassicAssert.AreEqual(PdfObjectType.IndirectReference, reference.GetObjectType());
            using var resolvedAgain = PdfObject.Resolve(reference);
            AssertInteger(42, resolvedAgain);
        }

        [Test]
        public void Resolve_DirectObject_ReturnsSameObject()
        {
            using var integer = PdfIntegerObject.Create();
            ClassicAssert.AreSame(integer, PdfObject.Resolve(integer));
        }

        [Test]
        public void Accessors_ResolveOnly_FollowReferenceChain()
        {
            using var reference = CreateReferenceChain(2, 42);
            using var key = PdfNameObject.CreateFromDecodedString("Key");
            using var dictionary = PdfDictionaryObject.Create();
            dictionary.Insert(key, reference);
            using var array = PdfArrayObject.Create();
            array.Append(reference);

            LibraryInstance.UpgradePolicy = UpgradePolicy.ResolveOnly;
            using var found = dictionary.Find(key);
            AssertInteger(42, found);
            ClassicAssert.IsTrue(dictionary.TryFind(key, out var tryFound));
            using (tryFound) {
                AssertInteger(42, tryFound);
            }

            using var element = array.GetValue(0);
            AssertInteger(42, element);
        }

        // Uses a small limit: native 2.4.0-alpha.3 needs seconds to follow a chain of 10 references,
        // and overflows the stack on a reference cycle
        [Test]
        public void ResolveOwned_StopsAtLimit()
        {
            using var resolved = PdfObject.ResolveOwned(CreateReferenceChain(4, 42), 4);
            AssertInteger(42, resolved);

            Assert.Throws<PdfManagedException>(() => PdfObject.ResolveOwned(CreateReferenceChain(4, 42), 3));
        }

        // A chain of the given number of references that ends with an integer.
        // All its objects except the returned reference are indirect objects of the file.
        private PdfIndirectReferenceObject CreateReferenceChain(int length, Int64 value)
        {
            using var integer = PdfIntegerObject.Create();
            integer.IntegerValue = value;
            AddToFile(integer);

            var reference = PdfIndirectReferenceObject.Create();
            reference.ReferencedObject = integer;
            for (int i = 1; i < length; ++i) {
                using var inner = reference;
                AddToFile(inner);
                reference = PdfIndirectReferenceObject.Create();
                reference.ReferencedObject = inner;
            }

            return reference;
        }

        private void AddToFile(PdfObject obj)
        {
            using var entry = _file.AllocateNewEntry();
            entry.Reference = obj;
        }

        private static void AssertInteger(Int64 expected, PdfObject obj)
        {
            ClassicAssert.AreEqual(PdfObjectType.Integer, obj.GetObjectType());
            using var integer = PdfIntegerObject.FromObject(obj);
            ClassicAssert.AreEqual(expected, integer.IntegerValue);
        }

        #endregion

        #region Content instruction accessor

        [Test]
        public void InstructionAt_PolicyNone_ReturnsBaseInstruction()
        {
            LibraryInstance.UpgradePolicy = UpgradePolicy.None;
            using var instruction = _instructions.At(0);
            ClassicAssert.AreEqual(typeof(PdfContentInstruction), instruction.GetType());
        }

        [TestCase(UpgradePolicy.ResolveOnly)]
        [TestCase(UpgradePolicy.Single)]
        public void InstructionAt_ResolveOnlyOrSingle_ReturnsOneLevel(UpgradePolicy policy)
        {
            LibraryInstance.UpgradePolicy = policy;
            using var instruction = _instructions.At(0);
            // One level upgrade: should be Operation or Object, not further derived
            ClassicAssert.IsTrue(
                instruction.GetType() == typeof(PdfContentOperation)
                || instruction.GetType() == typeof(PdfContentObject),
                $"Expected PdfContentOperation or PdfContentObject, got {instruction.GetType().Name}");
        }

        [Test]
        public void InstructionAt_PolicyFull_ReturnsLeafType()
        {
            LibraryInstance.UpgradePolicy = UpgradePolicy.Full;
            using var instruction = _instructions.At(0);
            // Full upgrade: should be a leaf type, not a base type
            ClassicAssert.AreNotEqual(typeof(PdfContentInstruction), instruction.GetType());
            ClassicAssert.AreNotEqual(typeof(PdfContentOperation), instruction.GetType());
            ClassicAssert.AreNotEqual(typeof(PdfContentObject), instruction.GetType());
        }

        #endregion

        #region Content operation accessor

        [Test]
        public void OperationAt_PolicyNone_ReturnsBaseOperation()
        {
            ClassicAssert.IsNotNull(_textObject, "No text object found in test PDF");

            LibraryInstance.UpgradePolicy = UpgradePolicy.None;
            using var operation = _textObject.GetOperationAt(0);
            ClassicAssert.AreEqual(typeof(PdfContentOperation), operation.GetType());
        }

        [TestCase(UpgradePolicy.ResolveOnly)]
        [TestCase(UpgradePolicy.Single)]
        [TestCase(UpgradePolicy.Full)]
        public void OperationAt_NonNone_ReturnsLeafType(UpgradePolicy policy)
        {
            ClassicAssert.IsNotNull(_textObject, "No text object found in test PDF");

            LibraryInstance.UpgradePolicy = policy;
            using var operation = _textObject.GetOperationAt(0);
            // Operation upgrade always goes to leaf type
            ClassicAssert.AreNotEqual(typeof(PdfContentOperation), operation.GetType());
            ClassicAssert.IsInstanceOf<PdfContentOperation>(operation);
        }

        #endregion
    }
}
