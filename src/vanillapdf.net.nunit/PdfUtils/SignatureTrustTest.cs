using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfUtils
{
    /// <summary>
    /// Certificate chains, revocation lists and certification of signed documents,
    /// with a root, an intermediate and a signer certificate generated for the tests.
    /// </summary>
    [TestFixture]
    public class SignatureTrustTest
    {
        private const string KeyPassword = "test";
        private static readonly string SourcePath = Path.Combine("Resources", "Granizo.pdf");

        private X509Certificate2 _root;
        private X509Certificate2 _intermediate;
        private X509Certificate2 _signer;

        [OneTimeSetUp]
        public void CreateCertificates()
        {
            _root = CreateCertificate("CN=Test Root", null, true);
            _intermediate = CreateCertificate("CN=Test Intermediate", _root, true);
            _signer = CreateCertificate("CN=Test Signer", _intermediate, false);
        }

        [OneTimeTearDown]
        public void DisposeCertificates()
        {
            _signer?.Dispose();
            _intermediate?.Dispose();
            _root?.Dispose();
        }

        [TestCase(PdfMessageDigestAlgorithmType.SHA3_256)]
        [TestCase(PdfMessageDigestAlgorithmType.SHA3_384)]
        [TestCase(PdfMessageDigestAlgorithmType.SHA3_512)]
        public void Sign_Sha3Digest_VerifiesAsValid(PdfMessageDigestAlgorithmType digest)
        {
            using var signed = SignSource(digest);
            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();

            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void AllowPartialChain_AcceptsTrustedIntermediate()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_intermediate);
            using var settings = SignatureVerificationSettings.Create();

            ClassicAssert.AreEqual(SignatureVerificationStatus.CertificateUntrusted, VerifyFirst(signed, store, settings));

            settings.AllowPartialChain = true;
            ClassicAssert.IsTrue(settings.AllowPartialChain);
            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void CheckRevocation_WithoutCrl_IsUnknown()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();
            settings.CheckRevocation = true;
            ClassicAssert.IsTrue(settings.CheckRevocation);

            ClassicAssert.AreEqual(SignatureVerificationStatus.RevocationUnknown, VerifyFirst(signed, store, settings));
        }

        [TestCase(false, false, SignatureVerificationStatus.Valid)]
        [TestCase(true, false, SignatureVerificationStatus.CertificateRevoked)]
        [TestCase(false, true, SignatureVerificationStatus.Valid)]
        [TestCase(true, true, SignatureVerificationStatus.CertificateRevoked)]
        public void CheckRevocation_WithCrl_ReportsRevokedSigner(bool revoked, bool pem, SignatureVerificationStatus expected)
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            AddCrl(store, CreateCrl(_root, null), pem);
            AddCrl(store, CreateCrl(_intermediate, revoked ? _signer : null), pem);

            using var settings = SignatureVerificationSettings.Create();
            settings.CheckRevocation = true;

            ClassicAssert.AreEqual(expected, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void Sign_SignedDocument_KeepsFirstSignatureValid()
        {
            using var signedOnce = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var signedTwice = PdfInputOutputStream.CreateFromMemory();
            using (var file = signedOnce.OpenInitialized())
            using (var document = PdfDocument.OpenFile(file)) {
                SignTo(document, signedTwice, PdfMessageDigestAlgorithmType.SHA256);
            }

            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();
            using var reopenedFile = signedTwice.OpenInitialized();
            using var reopened = PdfDocument.OpenFile(reopenedFile);
            using var catalog = reopened.GetCatalog();
            using var form = catalog.GetAcroForm();
            using var tree = form.GetFieldTree();

            ClassicAssert.AreEqual(2, tree.GetFieldCount());
            for (UInt64 i = 0; i < 2; ++i) {
                using var field = tree.GetField(i);
                using var signatureField = PdfSignatureField.FromField(field);
                using var signature = signatureField.GetValue();
                using var result = signature.Verify(reopened, store, settings);
                ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, result.Status);
            }
        }

        [Test]
        public void GetCertificationSignature_UncertifiedDocument_ReturnsNull()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var file = signed.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            ClassicAssert.IsNull(catalog.GetCertificationSignature());

            using var signature = GetFirstSignature(document);
            ClassicAssert.IsNull(signature.GetCertificationLevel());
        }

        [TestCase(1, PdfCertificationLevelType.NoChanges)]
        [TestCase(2, PdfCertificationLevelType.FormFillingAndSigning)]
        [TestCase(3, PdfCertificationLevelType.FormFillingSigningAndAnnotations)]
        public void GetCertificationLevel_ReturnsPermittedChanges(int permissions, PdfCertificationLevelType expected)
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            AddCertification(file, permissions);

            using var certification = catalog.GetCertificationSignature();
            ClassicAssert.IsNotNull(certification);
            ClassicAssert.AreEqual(expected, certification.GetCertificationLevel());
        }

        [Test]
        public void Sign_CertificationWithoutChanges_IsNotSupported()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            AddCertification(file, 1);

            using var destination = PdfInputOutputStream.CreateFromMemory();
            Assert.Throws<PdfNotSupportedException>(() => SignTo(document, destination, PdfMessageDigestAlgorithmType.SHA256));
        }

        // Only the entries that describe the certification, the signature has no value
        private static void AddCertification(PdfFile file, int permissions)
        {
            using var level = PdfIntegerObject.Create();
            level.IntegerValue = permissions;
            using var parameters = PdfDictionaryObject.Create();
            Insert(parameters, "P", level);

            using var method = PdfNameObject.CreateFromDecodedString("DocMDP");
            using var reference = PdfDictionaryObject.Create();
            Insert(reference, "TransformMethod", method);
            Insert(reference, "TransformParams", parameters);

            using var references = PdfArrayObject.Create();
            references.Append(reference);
            using var signature = PdfDictionaryObject.Create();
            Insert(signature, "Reference", references);

            using var permissionsDictionary = PdfDictionaryObject.Create();
            Insert(permissionsDictionary, "DocMDP", signature);

            using var chain = file.XrefChain;
            using var xref = chain.First();
            using var trailer = xref.GetTrailerDictionary();
            using var rootKey = PdfNameObject.CreateFromDecodedString("Root");
            using var catalogDictionary = trailer.FindAs<PdfDictionaryObject>(rootKey);
            Insert(catalogDictionary, "Perms", permissionsDictionary);
        }

        private static void Insert(PdfDictionaryObject dictionary, string key, PdfObject value)
        {
            using var name = PdfNameObject.CreateFromDecodedString(key);
            dictionary.Insert(name, value);
        }

        private PdfInputOutputStream SignSource(PdfMessageDigestAlgorithmType digest)
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            var stream = PdfInputOutputStream.CreateFromMemory();
            SignTo(document, stream, digest);
            return stream;
        }

        private void SignTo(PdfDocument document, PdfInputOutputStream stream, PdfMessageDigestAlgorithmType digest)
        {
            using var destination = PdfFile.CreateStream(stream, "signedStream");
            using var keyBuffer = PdfBuffer.CreateFromData(_signer.Export(X509ContentType.Pkcs12, KeyPassword));
            using var key = PdfPKCS12Key.CreateFromBuffer(keyBuffer, KeyPassword);
            using var settings = PdfDocumentSignatureSettings.Create();
            settings.SigningKey = key;
            settings.Digest = digest;
            document.Sign(destination, settings);
        }

        private static SignatureVerificationStatus VerifyFirst(PdfInputOutputStream stream, TrustedCertificateStore store, SignatureVerificationSettings settings)
        {
            using var file = stream.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var signature = GetFirstSignature(document);
            using var result = signature.Verify(document, store, settings);
            return result.Status;
        }

        private static PdfDigitalSignature GetFirstSignature(PdfDocument document)
        {
            using var catalog = document.GetCatalog();
            using var form = catalog.GetAcroForm();
            using var tree = form.GetFieldTree();
            using var field = tree.GetField(0);
            using var signatureField = PdfSignatureField.FromField(field);
            return signatureField.GetValue();
        }

        private static TrustedCertificateStore CreateStore(params X509Certificate2[] certificates)
        {
            var store = TrustedCertificateStore.Create();
            foreach (var certificate in certificates) {
                using var buffer = PdfBuffer.CreateFromData(certificate.RawData);
                store.AddCertificateFromDER(buffer);
            }

            return store;
        }

        private static void AddCrl(TrustedCertificateStore store, byte[] crl, bool pem)
        {
            if (pem) {
                using var pemBuffer = PdfBuffer.Create();
                pemBuffer.StringData = PemEncoding.WriteString("X509 CRL", crl);
                store.AddCrlFromPEM(pemBuffer);
                return;
            }

            using var derBuffer = PdfBuffer.CreateFromData(crl);
            store.AddCrlFromDER(derBuffer);
        }

        private static byte[] CreateCrl(X509Certificate2 issuer, X509Certificate2 revoked)
        {
            var builder = new CertificateRevocationListBuilder();
            if (revoked != null) {
                builder.AddEntry(revoked);
            }

            var now = DateTimeOffset.UtcNow;
            return builder.Build(issuer, 1, now.AddDays(1), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1, now.AddHours(-1));
        }

        private static X509Certificate2 CreateCertificate(string subject, X509Certificate2 issuer, bool authority)
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var usage = authority ? X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign : X509KeyUsageFlags.DigitalSignature;
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(authority, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(usage, true));
            request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));

            var now = DateTimeOffset.UtcNow;
            if (issuer == null) {
                return request.CreateSelfSigned(now.AddDays(-1), now.AddDays(30));
            }

            using var certificate = request.Create(issuer, issuer.NotBefore, issuer.NotAfter, RandomNumberGenerator.GetBytes(8));
            return certificate.CopyWithPrivateKey(key);
        }
    }
}
