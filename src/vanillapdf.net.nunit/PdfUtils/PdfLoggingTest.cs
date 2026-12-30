using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfUtils
{
    [TestFixture]
    public class PdfLoggingTest
    {
        private class PdfCustomLoggerContext : PdfCallbackLoggerContext
        {
            public override void SinkLog(PdfLoggingSeverity severity, string payload)
            {
            }

            public override void SinkFlush()
            {
            }
        }

        [Test]
        public void TestDisposeContextTwice()
        {
            var context = new PdfCustomLoggerContext();
            context.DisposeConcurrently();
            context.AssertDisposeKeepsOtherHandles();

            Assert.Throws<ObjectDisposedException>(() => PdfLogging.SetCallbackLogger(context));
        }

        [Test]
        public void TestInterface()
        {
            PdfLogging.Severity = PdfLoggingSeverity.Debug;
            ClassicAssert.AreEqual(PdfLoggingSeverity.Debug, PdfLogging.Severity);
        }
    }
}
