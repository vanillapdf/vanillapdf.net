using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfUtils
{
    [TestFixture]
    public class SignatureVerificationTest
    {
        internal const string PKCS12_KEY_BASE64 = @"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";

        #region SignatureVerificationStatus Enum

        [Test]
        public void TestSignatureVerificationStatusEnumValues()
        {
            var values = Enum.GetValues(typeof(SignatureVerificationStatus));
            ClassicAssert.AreEqual(14, values.Length, "SignatureVerificationStatus should have 14 values");

            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.Undefined));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.Valid));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.Invalid));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.CertificateExpired));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.CertificateNotYetValid));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.CertificateRevoked));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.CertificateUntrusted));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.DocumentModified));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.WeakAlgorithm));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.MissingCertificate));
            ClassicAssert.IsTrue(Enum.IsDefined(typeof(SignatureVerificationStatus), SignatureVerificationStatus.Unknown));

            // Appended by native 2.4.0-alpha.3, the numbers are part of the C API
            ClassicAssert.AreEqual(11, (int)SignatureVerificationStatus.RevocationUnknown);
            ClassicAssert.AreEqual(12, (int)SignatureVerificationStatus.MalformedSignature);
            ClassicAssert.AreEqual(13, (int)SignatureVerificationStatus.UnsupportedSignatureFormat);
        }

        #endregion

        #region TrustedCertificateStore

        [Test]
        public void TestTrustedCertificateStoreCreate()
        {
            using var store = TrustedCertificateStore.Create();
            ClassicAssert.IsNotNull(store);
        }

        [Test]
        public void TestTrustedCertificateStoreLoadSystemDefaults()
        {
            using var store = TrustedCertificateStore.Create();
            store.LoadSystemDefaults();
        }

        #endregion

        #region SignatureVerificationSettings

        [Test]
        public void TestSignatureVerificationSettingsCreate()
        {
            using var settings = SignatureVerificationSettings.Create();
            ClassicAssert.IsNotNull(settings);
        }

        [Test]
        public void TestSignatureVerificationSettingsDefaults()
        {
            using var settings = SignatureVerificationSettings.Create();

            // Test default values
            ClassicAssert.IsFalse(settings.SkipCertificateValidation);
            ClassicAssert.IsFalse(settings.CheckSigningTime);
            ClassicAssert.IsFalse(settings.AllowWeakAlgorithms);
            ClassicAssert.IsFalse(settings.CheckRevocation);
            ClassicAssert.IsFalse(settings.AllowPartialChain);
        }

        [Test]
        public void TestSignatureVerificationSettingsSkipCertificateValidation()
        {
            using var settings = SignatureVerificationSettings.Create();

            settings.SkipCertificateValidation = true;
            ClassicAssert.IsTrue(settings.SkipCertificateValidation);

            settings.SkipCertificateValidation = false;
            ClassicAssert.IsFalse(settings.SkipCertificateValidation);
        }

        [Test]
        public void TestSignatureVerificationSettingsCheckSigningTime()
        {
            using var settings = SignatureVerificationSettings.Create();

            settings.CheckSigningTime = true;
            ClassicAssert.IsTrue(settings.CheckSigningTime);

            settings.CheckSigningTime = false;
            ClassicAssert.IsFalse(settings.CheckSigningTime);
        }

        [Test]
        public void TestSignatureVerificationSettingsAllowWeakAlgorithms()
        {
            using var settings = SignatureVerificationSettings.Create();

            settings.AllowWeakAlgorithms = true;
            ClassicAssert.IsTrue(settings.AllowWeakAlgorithms);

            settings.AllowWeakAlgorithms = false;
            ClassicAssert.IsFalse(settings.AllowWeakAlgorithms);
        }

        #endregion

        #region Signing and Verification

        [Test]
        public void TestSignAndVerifySignature()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");
            string signedFile = Path.Combine(Path.GetTempPath(), $"signed_{Guid.NewGuid()}.pdf");

            try {
                SignDocument(sourceFile, signedFile);

                using var store = TrustedCertificateStore.Create();
                using var settings = SignatureVerificationSettings.Create();
                settings.SkipCertificateValidation = true;

                using var result = VerifySignedDocument(signedFile, store, settings);

                ClassicAssert.IsTrue(result.IsSignatureValid);
                ClassicAssert.IsTrue(result.IsDocumentIntact);
                ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, result.Status);
            } finally {
                if (File.Exists(signedFile)) {
                    File.Delete(signedFile);
                }
            }
        }

        [Test]
        public void TestVerificationResultProperties()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");
            string signedFile = Path.Combine(Path.GetTempPath(), $"signed_{Guid.NewGuid()}.pdf");

            try {
                SignDocument(sourceFile, signedFile);

                using var store = TrustedCertificateStore.Create();
                using var settings = SignatureVerificationSettings.Create();
                settings.SkipCertificateValidation = true;

                using var result = VerifySignedDocument(signedFile, store, settings);

                // Signer common name matches the test certificate exactly, without a null terminator
                ClassicAssert.AreEqual("TestUser3", result.SignerCommonName);

                // Message should be available, without a null terminator
                string message = result.Message;
                ClassicAssert.IsNotNull(message);
                ClassicAssert.IsFalse(message.EndsWith('\0'));

                // Signer certificate should be available
                using var signerCert = result.GetSignerCertificate();
                ClassicAssert.IsNotNull(signerCert);
                ClassicAssert.Greater(signerCert.Length, 0);

                // Certificate chain should have at least one entry
                int chainCount = result.CertificateChainCount;
                ClassicAssert.Greater(chainCount, 0);

                using var chainCert = result.GetCertificateChainAt(0);
                ClassicAssert.IsNotNull(chainCert);
                ClassicAssert.Greater(chainCert.Length, 0);
            } finally {
                if (File.Exists(signedFile)) {
                    File.Delete(signedFile);
                }
            }
        }

        [Test]
        public void TestSelfSignedCertificateIsUntrusted()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");
            string signedFile = Path.Combine(Path.GetTempPath(), $"signed_{Guid.NewGuid()}.pdf");

            try {
                SignDocument(sourceFile, signedFile);

                using var store = TrustedCertificateStore.Create();
                // Do NOT skip certificate validation - verify self-signed cert is untrusted
                using var result = VerifySignedDocument(signedFile, store);

                ClassicAssert.IsFalse(result.IsCertificateTrusted);
            } finally {
                if (File.Exists(signedFile)) {
                    File.Delete(signedFile);
                }
            }
        }

        #endregion

        #region AcroForm API

        [Test]
        public void TestAcroFormFromFile()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");
            string signedFile = Path.Combine(Path.GetTempPath(), $"signed_{Guid.NewGuid()}.pdf");

            try {
                SignDocument(sourceFile, signedFile);

                using var pdfFile = PdfFile.Open(signedFile);
                pdfFile.Initialize();
                using var document = PdfDocument.OpenFile(pdfFile);
                using var catalog = document.GetCatalog();
                using var acroForm = catalog.GetAcroForm();

                ClassicAssert.IsNotNull(acroForm);

                using var fields = acroForm.GetFieldTree();
                int sigFieldCount = 0;
                UInt64 count = fields.GetFieldCount();
                for (UInt64 i = 0; i < count; i++) {
                    using var field = fields.GetField(i);
                    if (field.GetFieldType() == PdfFieldType.Signature) {
                        sigFieldCount++;
                    }
                }

                ClassicAssert.Greater(sigFieldCount, 0);
            } finally {
                if (File.Exists(signedFile)) {
                    File.Delete(signedFile);
                }
            }
        }

        [Test]
        public void TestSignatureFieldProperties()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");
            string signedFile = Path.Combine(Path.GetTempPath(), $"signed_{Guid.NewGuid()}.pdf");

            try {
                SignDocument(sourceFile, signedFile);

                using var pdfFile = PdfFile.Open(signedFile);
                pdfFile.Initialize();
                using var document = PdfDocument.OpenFile(pdfFile);
                using var catalog = document.GetCatalog();
                using var acroForm = catalog.GetAcroForm();

                ClassicAssert.IsNotNull(acroForm);

                using var fields = acroForm.GetFieldTree();
                UInt64 count = fields.GetFieldCount();
                for (UInt64 i = 0; i < count; i++) {
                    using var field = fields.GetField(i);
                    if (field.GetFieldType() != PdfFieldType.Signature) {
                        continue;
                    }

                    using var sigField = PdfSignatureField.FromField(field);
                    using var sig = sigField.GetValue();
                    ClassicAssert.IsNotNull(sig);
                    break;
                }
            } finally {
                if (File.Exists(signedFile)) {
                    File.Delete(signedFile);
                }
            }
        }

        [Test]
        public void TestAcroFormFromUnsignedFile()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");

            using var pdfFile = PdfFile.Open(sourceFile);
            pdfFile.Initialize();
            using var document = PdfDocument.OpenFile(pdfFile);
            using var catalog = document.GetCatalog();
            using var acroForm = catalog.GetAcroForm();

            ClassicAssert.IsNull(acroForm);
        }

        #endregion

        #region DigitalSignature Metadata

        [Test]
        public void TestDigitalSignatureMetadata()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");

            using var signedStream = PdfInputOutputStream.CreateFromMemory();
            using var currentTime = PdfDate.CreateCurrent();
            SignDocumentToStream(sourceFile, signedStream, "Test Signer", "Test City", "Integration testing", currentTime);

            using var pdfFile = PdfFile.OpenStream(signedStream, "signedStream");
            pdfFile.Initialize();
            using var document = PdfDocument.OpenFile(pdfFile);
            using var sig = FindFirstDigitalSignature(document);
            ClassicAssert.IsNotNull(sig);

            using var name = sig.Name;
            ClassicAssert.IsNotNull(name);
            ClassicAssert.AreEqual("Test Signer", name.Value.StringData);

            using var location = sig.Location;
            ClassicAssert.IsNotNull(location);
            ClassicAssert.AreEqual("Test City", location.Value.StringData);

            using var reason = sig.Reason;
            ClassicAssert.IsNotNull(reason);
            ClassicAssert.AreEqual("Integration testing", reason.Value.StringData);

            using var signingTime = sig.SigningTime;
            ClassicAssert.IsNotNull(signingTime);
            ClassicAssert.GreaterOrEqual(signingTime.Year, 2026);

            using var contents = sig.Contents;
            ClassicAssert.IsNotNull(contents);
            ClassicAssert.Greater(contents.Value.Length, 0);
        }

        [Test]
        public void TestDigitalSignatureMetadataMissing()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");

            using var signedStream = PdfInputOutputStream.CreateFromMemory();
            SignDocumentToStream(sourceFile, signedStream);

            using var pdfFile = PdfFile.OpenStream(signedStream, "signedStream");
            pdfFile.Initialize();
            using var document = PdfDocument.OpenFile(pdfFile);
            using var sig = FindFirstDigitalSignature(document);
            ClassicAssert.IsNotNull(sig);

            ClassicAssert.IsNull(sig.Name);
            ClassicAssert.IsNull(sig.Location);
            ClassicAssert.IsNull(sig.Reason);
            ClassicAssert.IsNull(sig.ContactInfo);
        }

        [Test]
        public void TestDigitalSignatureByteRange()
        {
            string sourceFile = Path.Combine("Resources", "Granizo.pdf");

            using var signedStream = PdfInputOutputStream.CreateFromMemory();
            SignDocumentToStream(sourceFile, signedStream);

            using var pdfFile = PdfFile.OpenStream(signedStream, "signedStream");
            pdfFile.Initialize();
            using var document = PdfDocument.OpenFile(pdfFile);
            using var sig = FindFirstDigitalSignature(document);
            ClassicAssert.IsNotNull(sig);

            using var byteRange = sig.ByteRange;
            ClassicAssert.IsNotNull(byteRange);

            UInt64 rangeCount = byteRange.GetSize();
            ClassicAssert.Greater(rangeCount, 0);

            // Ranges must be ascending and non-overlapping
            Int64 previousEnd = 0;
            for (UInt64 i = 0; i < rangeCount; i++) {
                using var range = byteRange.GetValueAt(i);
                using var offset = range.Offset;
                using var length = range.Length;

                ClassicAssert.GreaterOrEqual(offset.IntegerValue, previousEnd);
                ClassicAssert.GreaterOrEqual(length.IntegerValue, 0);
                previousEnd = offset.IntegerValue + length.IntegerValue;
            }
        }

        #endregion

        #region Stability

        [Test]
        public void TestTrustedCertificateStoreStability()
        {
            for (int i = 0; i < OneTimeSetup.STABILITY_REPEAT_COUNT; ++i) {
                TrustedCertificateStore.Create();
            }

            GC.Collect();
        }

        [Test]
        public void TestSignatureVerificationSettingsStability()
        {
            for (int i = 0; i < OneTimeSetup.STABILITY_REPEAT_COUNT; ++i) {
                SignatureVerificationSettings.Create();
            }

            GC.Collect();
        }

        #endregion

        private static void SignDocument(string sourceFile, string signedFile)
        {
            using var file = PdfFile.Open(sourceFile);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var destFile = PdfFile.Create(signedFile);
            using var signSettings = PdfDocumentSignatureSettings.Create();
            using var keyBuffer = PdfBuffer.Create();
            keyBuffer.Data = Convert.FromBase64String(PKCS12_KEY_BASE64);
            using var key = PdfPKCS12Key.CreateFromBuffer(keyBuffer, null);

            signSettings.SigningKey = key;
            signSettings.Digest = PdfMessageDigestAlgorithmType.SHA256;
            document.Sign(destFile, signSettings);
        }

        private static void SignDocumentToStream(string sourceFile, PdfInputOutputStream signedStream)
        {
            using var file = PdfFile.Open(sourceFile);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var destFile = PdfFile.CreateStream(signedStream, "signedStream");
            using var signSettings = PdfDocumentSignatureSettings.Create();
            using var keyBuffer = PdfBuffer.Create();
            keyBuffer.Data = Convert.FromBase64String(PKCS12_KEY_BASE64);
            using var key = PdfPKCS12Key.CreateFromBuffer(keyBuffer, null);

            signSettings.SigningKey = key;
            signSettings.Digest = PdfMessageDigestAlgorithmType.SHA256;
            document.Sign(destFile, signSettings);
        }

        private static void SignDocumentToStream(string sourceFile, PdfInputOutputStream signedStream, string name, string location, string reason, PdfDate signingTime)
        {
            using var file = PdfFile.Open(sourceFile);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var destFile = PdfFile.CreateStream(signedStream, "signedStream");
            using var signSettings = PdfDocumentSignatureSettings.Create();
            using var keyBuffer = PdfBuffer.Create();
            keyBuffer.Data = Convert.FromBase64String(PKCS12_KEY_BASE64);
            using var key = PdfPKCS12Key.CreateFromBuffer(keyBuffer, null);

            using var nameObject = PdfLiteralStringObject.CreateFromDecodedString(name);
            using var locationObject = PdfLiteralStringObject.CreateFromDecodedString(location);
            using var reasonObject = PdfLiteralStringObject.CreateFromDecodedString(reason);

            signSettings.SigningKey = key;
            signSettings.Digest = PdfMessageDigestAlgorithmType.SHA256;
            signSettings.Name = nameObject;
            signSettings.Location = locationObject;
            signSettings.Reason = reasonObject;
            signSettings.SigningTime = signingTime;
            document.Sign(destFile, signSettings);
        }

        private static PdfDigitalSignature FindFirstDigitalSignature(PdfDocument document)
        {
            using var catalog = document.GetCatalog();
            using var acroForm = catalog.GetAcroForm();
            using var fields = acroForm.GetFieldTree();

            UInt64 count = fields.GetFieldCount();
            for (UInt64 i = 0; i < count; i++) {
                using var field = fields.GetField(i);
                if (field.GetFieldType() != PdfFieldType.Signature) {
                    continue;
                }

                using var sigField = PdfSignatureField.FromField(field);
                var sig = sigField.GetValue();
                if (sig != null) {
                    return sig;
                }
            }

            return null;
        }

        private static SignatureVerificationResult VerifySignedDocument(string signedFile, TrustedCertificateStore store, SignatureVerificationSettings settings = null)
        {
            using var pdfFile = PdfFile.Open(signedFile);
            pdfFile.Initialize();
            using var document = PdfDocument.OpenFile(pdfFile);
            using var catalog = document.GetCatalog();
            using var acroForm = catalog.GetAcroForm();
            using var fields = acroForm.GetFieldTree();

            UInt64 count = fields.GetFieldCount();
            for (UInt64 i = 0; i < count; i++) {
                using var field = fields.GetField(i);
                if (field.GetFieldType() != PdfFieldType.Signature) {
                    continue;
                }

                using var sigField = PdfSignatureField.FromField(field);
                using var sig = sigField.GetValue();
                if (sig != null) {
                    return sig.Verify(document, store, settings);
                }
            }

            throw new InvalidOperationException("No signed signature fields found in signed document.");
        }
    }
}
