using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSyntax
{
    [TestFixture]
    public class PdfFileWriterTest
    {
        public class PdfCustomFileWriterObserverContext : PdfFileWriterObserverContext
        {
            public int InitializingCount { get; private set; }
            public int FinalizingCount { get; private set; }

            public override uint OnAfterEntryOffsetRecalculation(PdfXrefEntry data)
            {
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnAfterObjectOffsetRecalculation(PdfObject data)
            {
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnAfterObjectWrite(PdfObject data)
            {
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnAfterOutputFlush(PdfInputOutputStream data)
            {
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnBeforeEntryOffsetRecalculation(PdfXrefEntry data)
            {
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnBeforeObjectOffsetRecalculation(PdfObject data)
            {
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnBeforeObjectWrite(PdfObject data)
            {
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnBeforeOutputFlush(PdfInputOutputStream data)
            {
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnFinalizing(PdfInputOutputStream data)
            {
                FinalizingCount++;
                return PdfReturnValues.ERROR_SUCCESS;
            }

            public override uint OnInitializing(PdfInputOutputStream data)
            {
                InitializingCount++;
                return PdfReturnValues.ERROR_SUCCESS;
            }
        }

        [Test]
        public void TestWrite()
        {
            foreach (var sourcePath in OneTimeSetup.TEST_DOCUMENTS) {
                TestWriteInternal(sourcePath);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestObserverDoesNotReleaseDestinationStream(bool incremental)
        {
            using var context = new PdfCustomFileWriterObserverContext();
            using var observer = PdfFileWriterObserver.CreateCustom(context);
            using var writer = PdfFileWriter.Create();
            writer.Subscribe(observer);

            using var source = PdfFile.Open(Path.Combine("Resources", "minimalist.pdf"));
            source.Initialize();
            using var stream = PdfInputOutputStream.CreateFromMemory();
            using (var destination = PdfFile.CreateStream(stream, "destination")) {
                if (incremental) {
                    writer.WriteIncremental(source, destination);
                } else {
                    writer.Write(source, destination);
                }
            }

            ClassicAssert.AreEqual(1, context.InitializingCount);
            ClassicAssert.AreEqual(1, context.FinalizingCount);

            // The stream is still usable after the callbacks and the destination file released it
            using var written = stream.OpenInitialized();
            using var document = PdfDocument.OpenFile(written);
            using var catalog = document.GetCatalog();
            ClassicAssert.IsNotNull(catalog);
        }

        [Test]
        public void TestDisposeContextTwice()
        {
            var context = new PdfCustomFileWriterObserverContext();
            context.DisposeConcurrently();
            context.AssertDisposeKeepsOtherHandles();

            Assert.Throws<ObjectDisposedException>(() => PdfFileWriterObserver.CreateCustom(context));
        }

        [Test]
        public void TestLicensing()
        {
            try {
                PdfCustomFileWriterObserverContext observerContext = new PdfCustomFileWriterObserverContext();
                PdfFileWriterObserver fileWriterObserver = PdfFileWriterObserver.CreateCustom(observerContext);
            }
            catch (Exception ex) {
                ClassicAssert.IsTrue(ex is PdfLicenseRequiredException);
            }
        }

        private void TestWriteInternal(string sourcePath)
        {
            using var sourceStream = PdfInputOutputStream.CreateFromFile(sourcePath);
            using var destinationStream = PdfInputOutputStream.CreateFromMemory();

            using var sourceFile = PdfFile.OpenStream(sourceStream, "sourceStream");
            sourceFile.Initialize();

            using var destinationFile = PdfFile.CreateStream(destinationStream, "destinationStream");

            using var writer = PdfFileWriter.Create();
            writer.Write(sourceFile, destinationFile);
        }
    }
}
