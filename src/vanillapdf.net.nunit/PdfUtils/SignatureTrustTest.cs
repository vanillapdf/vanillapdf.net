using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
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
            using (var key = CreateKey(_signer))
            using (var file = signedOnce.OpenInitialized())
            using (var document = PdfDocument.OpenFile(file)) {
                SignTo(document, signedTwice, key, PdfMessageDigestAlgorithmType.SHA256);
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
            using var key = CreateKey(_signer);
            Assert.Throws<PdfNotSupportedException>(() => SignTo(document, destination, key, PdfMessageDigestAlgorithmType.SHA256));
        }

        [Test]
        public void Verify_ChangedDocument_IsInvalid()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            byte[] data = ReadAll(signed);

            // One byte inside of a stream, so the structure of the file stays intact
            int offset = data.AsSpan().IndexOf("endstream"u8) - 10;
            Assert.That(offset, Is.GreaterThan(0));
            data[offset] ^= 0x01;

            using var changedBuffer = PdfBuffer.CreateFromData(data);
            using var changed = PdfInputOutputStream.CreateFromMemory();
            changed.WriteBuffer(changedBuffer);

            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();
            using var file = changed.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var signature = GetFirstSignature(document);
            using var result = signature.Verify(document, store, settings);

            ClassicAssert.AreEqual(SignatureVerificationStatus.Invalid, result.Status);
            ClassicAssert.IsFalse(result.IsDocumentIntact);
            ClassicAssert.IsFalse(result.IsSignatureValid);
        }

        [TestCase(-20, -10, SignatureVerificationStatus.CertificateExpired)]
        [TestCase(10, 20, SignatureVerificationStatus.CertificateNotYetValid)]
        public void Verify_SignerOutsideOfValidity_ReportsReason(int notBeforeHours, int notAfterHours, SignatureVerificationStatus expected)
        {
            var now = DateTimeOffset.UtcNow;
            using var signer = CreateSigner(now.AddHours(notBeforeHours), now.AddHours(notAfterHours));
            using var signed = SignSource(signer, PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();

            ClassicAssert.AreEqual(expected, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void CheckSigningTime_AcceptsSignerExpiredAfterSigning()
        {
            // The signing time is always the current time, so the certificate has to expire during the test
            var expiration = DateTimeOffset.UtcNow.AddSeconds(4);
            using var signer = CreateSigner(expiration.AddHours(-1), expiration);
            using var signed = SignSource(signer, PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();

            var remaining = expiration.AddSeconds(1.5) - DateTimeOffset.UtcNow;
            if (remaining > TimeSpan.Zero) {
                Thread.Sleep(remaining);
            }

            ClassicAssert.AreEqual(SignatureVerificationStatus.CertificateExpired, VerifyFirst(signed, store, settings));

            settings.CheckSigningTime = true;
            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void AllowWeakAlgorithms_AcceptsSha1()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA1);
            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();

            ClassicAssert.AreEqual(SignatureVerificationStatus.WeakAlgorithm, VerifyFirst(signed, store, settings));

            settings.AllowWeakAlgorithms = true;
            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void Verify_DamagedSignatureDictionary_ReportsReason()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            using var file = signed.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var signature = GetFirstSignature(document);
            using var dictionary = GetFirstSignatureDictionary(document);

            using var subFilterKey = PdfNameObject.CreateFromDecodedString("SubFilter");
            using var unsupported = PdfNameObject.CreateFromDecodedString("adbe.x509.rsa_sha1");
            using var supported = PdfNameObject.CreateFromDecodedString("adbe.pkcs7.detached");
            dictionary[subFilterKey] = unsupported;
            ClassicAssert.AreEqual(SignatureVerificationStatus.UnsupportedSignatureFormat, Verify(signature, document, store));

            dictionary[subFilterKey] = supported;
            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, Verify(signature, document, store));

            using var contentsKey = PdfNameObject.CreateFromDecodedString("Contents");
            using var damaged = PdfHexadecimalStringObject.CreateFromDecodedString("not a CMS structure");
            dictionary[contentsKey] = damaged;
            ClassicAssert.AreEqual(SignatureVerificationStatus.MalformedSignature, Verify(signature, document, store));

            dictionary.Remove(contentsKey);
            ClassicAssert.AreEqual(SignatureVerificationStatus.MalformedSignature, Verify(signature, document, store));
        }

        [Test]
        public void AddCertificateFromPEM_TrustsTheSameChain()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var store = TrustedCertificateStore.Create();
            foreach (var certificate in new[] { _root, _intermediate }) {
                using var pem = PdfBuffer.Create();
                pem.StringData = certificate.ExportCertificatePem();
                store.AddCertificateFromPEM(pem);
            }

            using var settings = SignatureVerificationSettings.Create();
            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void TrustStore_RejectsDamagedData()
        {
            using var store = TrustedCertificateStore.Create();
            using var damaged = PdfBuffer.Create();
            damaged.StringData = "neither PEM nor DER";

            Assert.Throws<PdfCryptoErrorException>(() => store.AddCertificateFromPEM(damaged));
            Assert.Throws<PdfCryptoErrorException>(() => store.AddCertificateFromDER(damaged));
            Assert.Throws<PdfCryptoErrorException>(() => store.AddCrlFromPEM(damaged));
            Assert.Throws<PdfCryptoErrorException>(() => store.AddCrlFromDER(damaged));
        }

        [Test]
        public void AddCrlFromPEM_OneDamagedCrl_AddsNone()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            AddCrl(store, CreateCrl(_root, null), true);

            using var bundle = PdfBuffer.Create();
            bundle.StringData = PemEncoding.WriteString("X509 CRL", CreateCrl(_intermediate, null))
                + "\n" + PemEncoding.WriteString("X509 CRL", new byte[] { 1, 2, 3 });
            Assert.Throws<PdfCryptoErrorException>(() => store.AddCrlFromPEM(bundle));

            using var settings = SignatureVerificationSettings.Create();
            settings.CheckRevocation = true;
            ClassicAssert.AreEqual(SignatureVerificationStatus.RevocationUnknown, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void CheckRevocation_RevokedIntermediate_IsRevoked()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            AddCrl(store, CreateCrl(_root, _intermediate), false);
            AddCrl(store, CreateCrl(_intermediate, null), false);

            using var settings = SignatureVerificationSettings.Create();
            settings.CheckRevocation = true;
            ClassicAssert.AreEqual(SignatureVerificationStatus.CertificateRevoked, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void CheckRevocation_ExpiredCrl_IsUnknown()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            AddCrl(store, CreateCrl(_root, null), false);
            AddCrl(store, CreateCrl(_intermediate, null, DateTimeOffset.UtcNow.AddHours(-1)), false);

            using var settings = SignatureVerificationSettings.Create();
            settings.CheckRevocation = true;
            ClassicAssert.AreEqual(SignatureVerificationStatus.RevocationUnknown, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void Verify_ReturnsEmbeddedCertificates()
        {
            // The chain holds the certificates embedded in the signature, the root comes only from the store
            using var intermediate = X509CertificateLoader.LoadCertificate(_intermediate.RawData);
            var embedded = new X509Certificate2Collection { _signer, intermediate };
            using var keyBuffer = PdfBuffer.CreateFromData(embedded.Export(X509ContentType.Pkcs12, KeyPassword));
            using var key = PdfPKCS12Key.CreateFromBuffer(keyBuffer, KeyPassword);
            using var signed = SignSource(key, PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();
            using var file = signed.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var signature = GetFirstSignature(document);
            using var result = signature.Verify(document, store, settings);

            ClassicAssert.IsTrue(result.IsCertificateTrusted);
            ClassicAssert.AreEqual("Test Signer", result.SignerCommonName);
            using var signerCertificate = result.GetSignerCertificate();
            CollectionAssert.AreEqual(_signer.RawData, signerCertificate.ToArray());

            var expected = new[] { _signer, _intermediate };
            ClassicAssert.AreEqual(expected.Length, result.CertificateChainCount);
            for (int i = 0; i < expected.Length; ++i) {
                using var certificate = result.GetCertificateChainAt(i);
                CollectionAssert.AreEqual(expected[i].RawData, certificate.ToArray());
            }
        }

        [Test]
        public void SignatureVerifier_VerifiesRawBytes()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            byte[] data = ReadAll(signed);
            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();
            using var file = signed.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var signature = GetFirstSignature(document);

            using var signedBytes = new MemoryStream();
            using var ranges = signature.ByteRange;
            for (UInt64 i = 0; i < ranges.GetSize(); ++i) {
                using var range = ranges.GetValueAt(i);
                using var offset = range.Offset;
                using var length = range.Length;
                signedBytes.Write(data, (int)offset.IntegerValue, (int)length.IntegerValue);
            }

            using var contents = signature.Contents;
            using var contentsValue = contents.Value;
            using var signedBuffer = PdfBuffer.CreateFromData(signedBytes.ToArray());
            using var result = SignatureVerifier.Verify(signedBuffer, contentsValue, store, settings);
            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, result.Status);
        }

        [Test]
        public void Sign_CadesSubFilter_VerifiesAsValid()
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            using var signed = PdfInputOutputStream.CreateFromMemory();
            using (var destination = PdfFile.CreateStream(signed, "signedStream")) {
                using var key = CreateKey(_signer);
                using var cades = PdfNameObject.CreateFromDecodedString("ETSI.CAdES.detached");
                using var signSettings = PdfDocumentSignatureSettings.Create();
                signSettings.SigningKey = key;
                signSettings.Digest = PdfMessageDigestAlgorithmType.SHA256;
                signSettings.SubFilter = cades;
                document.Sign(destination, signSettings);
            }

            using var store = CreateStore(_root, _intermediate);
            using var signedFile = signed.OpenInitialized();
            using var signedDocument = PdfDocument.OpenFile(signedFile);
            using var signature = GetFirstSignature(signedDocument);
            using var subFilter = signature.SubFilter;
            ClassicAssert.AreEqual("ETSI.CAdES.detached", (string)subFilter);
            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, Verify(signature, signedDocument, store));
        }

        [Test]
        public void Sign_EcdsaKey_VerifiesAsValid()
        {
            using var signer = CreateEcdsaSigner();
            using var signed = SignSource(signer, PdfMessageDigestAlgorithmType.SHA256);
            using var store = CreateStore(_root, _intermediate);
            using var settings = SignatureVerificationSettings.Create();

            ClassicAssert.AreEqual(SignatureVerificationStatus.Valid, VerifyFirst(signed, store, settings));
        }

        [Test]
        public void SignField_SignedField_IsRejected()
        {
            using var signed = SignSource(PdfMessageDigestAlgorithmType.SHA256);
            using var file = signed.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            using var form = catalog.GetAcroForm();
            using var tree = form.GetFieldTree();
            using var field = tree.GetField(0);

            using var key = CreateKey(_signer);
            using var settings = PdfDocumentSignatureSettings.Create();
            settings.SigningKey = key;
            settings.Digest = PdfMessageDigestAlgorithmType.SHA256;
            using var stream = PdfInputOutputStream.CreateFromMemory();
            using var destination = PdfFile.CreateStream(stream, "signedStream");
            Assert.Throws<PdfParameterValueException>(() => document.SignField(destination, field.GetQualifiedName(), settings));
        }

        [Test]
        public void PKCS12Key_CreateFromFile_ChecksPassword()
        {
            string path = Path.Combine(Path.GetTempPath(), $"key_{Guid.NewGuid()}.p12");
            try {
                File.WriteAllBytes(path, _signer.Export(X509ContentType.Pkcs12, KeyPassword));

                using var key = PdfPKCS12Key.CreateFromFile(path, KeyPassword);
                ClassicAssert.IsNotNull(key);
                Assert.Throws<PdfCryptoErrorException>(() => PdfPKCS12Key.CreateFromFile(path, "wrong"));
            } finally {
                File.Delete(path);
            }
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
            return SignSource(_signer, digest);
        }

        private static PdfInputOutputStream SignSource(X509Certificate2 signer, PdfMessageDigestAlgorithmType digest)
        {
            using var key = CreateKey(signer);
            return SignSource(key, digest);
        }

        private static PdfInputOutputStream SignSource(PdfPKCS12Key key, PdfMessageDigestAlgorithmType digest)
        {
            using var file = PdfFile.Open(SourcePath);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            var stream = PdfInputOutputStream.CreateFromMemory();
            SignTo(document, stream, key, digest);
            return stream;
        }

        private static void SignTo(PdfDocument document, PdfInputOutputStream stream, PdfPKCS12Key key, PdfMessageDigestAlgorithmType digest)
        {
            using var destination = PdfFile.CreateStream(stream, "signedStream");
            using var settings = PdfDocumentSignatureSettings.Create();
            settings.SigningKey = key;
            settings.Digest = digest;
            document.Sign(destination, settings);
        }

        private static PdfPKCS12Key CreateKey(X509Certificate2 certificate)
        {
            using var buffer = PdfBuffer.CreateFromData(certificate.Export(X509ContentType.Pkcs12, KeyPassword));
            return PdfPKCS12Key.CreateFromBuffer(buffer, KeyPassword);
        }

        private static byte[] ReadAll(PdfInputOutputStream stream)
        {
            // Signing ends with a write into the reserved space, so the output position is not the length.
            // Read returns only the available data.
            Int64 maximum = new FileInfo(SourcePath).Length + 1024 * 1024;
            stream.InputPosition = 0;
            return stream.Read(maximum);
        }

        private static SignatureVerificationStatus VerifyFirst(PdfInputOutputStream stream, TrustedCertificateStore store, SignatureVerificationSettings settings)
        {
            using var file = stream.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);
            using var signature = GetFirstSignature(document);
            using var result = signature.Verify(document, store, settings);
            return result.Status;
        }

        private static SignatureVerificationStatus Verify(PdfDigitalSignature signature, PdfDocument document, TrustedCertificateStore store)
        {
            using var settings = SignatureVerificationSettings.Create();
            using var result = signature.Verify(document, store, settings);
            return result.Status;
        }

        private static PdfDictionaryObject GetFirstSignatureDictionary(PdfDocument document)
        {
            using var catalog = document.GetCatalog();
            using var form = catalog.GetAcroForm();
            using var tree = form.GetFieldTree();
            using var field = tree.GetField(0);
            using var fieldDictionary = field.BaseObject;
            using var valueKey = PdfNameObject.CreateFromDecodedString("V");
            return fieldDictionary.FindAs<PdfDictionaryObject>(valueKey);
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
            return CreateCrl(issuer, revoked, DateTimeOffset.UtcNow.AddDays(1));
        }

        private static byte[] CreateCrl(X509Certificate2 issuer, X509Certificate2 revoked, DateTimeOffset nextUpdate)
        {
            var builder = new CertificateRevocationListBuilder();
            if (revoked != null) {
                builder.AddEntry(revoked);
            }

            return builder.Build(issuer, 1, nextUpdate, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1, nextUpdate.AddDays(-2));
        }

        private static X509Certificate2 CreateCertificate(string subject, X509Certificate2 issuer, bool authority)
        {
            var now = DateTimeOffset.UtcNow;
            using var key = RSA.Create(2048);
            var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            AddExtensions(request, authority);
            if (issuer == null) {
                return request.CreateSelfSigned(now.AddDays(-1), now.AddDays(30));
            }

            using var certificate = Issue(request, issuer, issuer.NotBefore, issuer.NotAfter);
            return certificate.CopyWithPrivateKey(key);
        }

        // The key has to be a new one, macOS can't attach the key of an existing certificate to another one
        private X509Certificate2 CreateSigner(DateTimeOffset notBefore, DateTimeOffset notAfter)
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=Test Signer", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            AddExtensions(request, false);
            using var certificate = Issue(request, _intermediate, notBefore, notAfter);
            return certificate.CopyWithPrivateKey(key);
        }

        private X509Certificate2 CreateEcdsaSigner()
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request = new CertificateRequest("CN=Test ECDSA Signer", key, HashAlgorithmName.SHA256);
            AddExtensions(request, false);
            using var certificate = Issue(request, _intermediate, _intermediate.NotBefore, _intermediate.NotAfter);
            return certificate.CopyWithPrivateKey(key);
        }

        private static X509Certificate2 Issue(CertificateRequest request, X509Certificate2 issuer, DateTimeOffset notBefore, DateTimeOffset notAfter)
        {
            using var issuerKey = issuer.GetRSAPrivateKey();
            var generator = X509SignatureGenerator.CreateForRSA(issuerKey, RSASignaturePadding.Pkcs1);
            return request.Create(issuer.SubjectName, generator, notBefore, notAfter, RandomNumberGenerator.GetBytes(8));
        }

        private static void AddExtensions(CertificateRequest request, bool authority)
        {
            var usage = authority ? X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign : X509KeyUsageFlags.DigitalSignature;
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(authority, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(usage, true));
            request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
        }
    }
}
