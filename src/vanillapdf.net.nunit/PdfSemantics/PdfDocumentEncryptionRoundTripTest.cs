using System.IO;
using System.Text;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using vanillapdf.net.PdfSemantics;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;

namespace vanillapdf.net.nunit.PdfSemantics
{
    /// <summary>
    /// Exercises the managed encryption binding path end to end, entirely in memory:
    /// apply encryption settings, save to an in-memory stream, reopen, and decrypt.
    /// This guards the interop wiring (password buffer marshaling, AddEncryption /
    /// SaveFile / SetEncryptionPassword return handling and SafeHandle lifetime)
    /// rather than the native crypto correctness, which is covered in the native library.
    /// </summary>
    [TestFixture]
    public class PdfDocumentEncryptionRoundTripTest
    {
        private const string UserPassword = "user-secret";
        private const string OwnerPassword = "owner-secret";

        private static readonly string SourceDocument = Path.Combine("Resources", "19005-1_FAQ.PDF");

        [TestCase(PdfEncryptionAlgorithmType.AES, 128)]
        [TestCase(PdfEncryptionAlgorithmType.AES, 256)]
        [TestCase(PdfEncryptionAlgorithmType.RC4, 128)]
        public void EncryptedDocument_ReopensAsEncrypted_AndDecryptsWithUserPassword(
            PdfEncryptionAlgorithmType algorithm, int keyLength)
        {
            using var stream = PdfInputOutputStream.CreateFromMemory();
            EncryptToStream(SourceDocument, stream, algorithm, keyLength);

            using var file = PdfFile.OpenStream(stream, "encryptedStream");
            file.Initialize();

            ClassicAssert.IsTrue(file.Encrypted);
            ClassicAssert.IsTrue(file.SetEncryptionPassword(UserPassword));

            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            ClassicAssert.IsNotNull(catalog);
        }

        [TestCase(PdfEncryptionAlgorithmType.AES, 128)]
        [TestCase(PdfEncryptionAlgorithmType.AES, 256)]
        [TestCase(PdfEncryptionAlgorithmType.RC4, 128)]
        public void EncryptedDocument_DecryptsWithOwnerPassword(
            PdfEncryptionAlgorithmType algorithm, int keyLength)
        {
            using var stream = PdfInputOutputStream.CreateFromMemory();
            EncryptToStream(SourceDocument, stream, algorithm, keyLength);

            using var file = PdfFile.OpenStream(stream, "encryptedStream");
            file.Initialize();

            ClassicAssert.IsTrue(file.SetEncryptionPassword(OwnerPassword));

            using var document = PdfDocument.OpenFile(file);
            using var catalog = document.GetCatalog();
            ClassicAssert.IsNotNull(catalog);
        }

        [TestCase(PdfEncryptionAlgorithmType.AES, 128)]
        [TestCase(PdfEncryptionAlgorithmType.AES, 256)]
        [TestCase(PdfEncryptionAlgorithmType.RC4, 128)]
        public void EncryptedDocument_RejectsWrongPassword(
            PdfEncryptionAlgorithmType algorithm, int keyLength)
        {
            using var stream = PdfInputOutputStream.CreateFromMemory();
            EncryptToStream(SourceDocument, stream, algorithm, keyLength);

            using var file = PdfFile.OpenStream(stream, "encryptedStream");
            file.Initialize();

            ClassicAssert.IsTrue(file.Encrypted);
            ClassicAssert.IsFalse(file.SetEncryptionPassword("definitely-wrong-password"));
        }

        [TestCase(PdfEncryptionAlgorithmType.AES, 128)]
        [TestCase(PdfEncryptionAlgorithmType.AES, 256)]
        [TestCase(PdfEncryptionAlgorithmType.RC4, 128)]
        public void EncryptedDocument_GrantsRequestedPermissions(PdfEncryptionAlgorithmType algorithm, int keyLength)
        {
            const PdfUserAccessPermissionFlags permissions = PdfUserAccessPermissionFlags.PrintDegraded | PdfUserAccessPermissionFlags.CopyAndExtract;

            using var stream = PdfInputOutputStream.CreateFromMemory();
            EncryptToStream(SourceDocument, stream, algorithm, keyLength, permissions);

            using var file = stream.OpenInitialized();
            ClassicAssert.IsTrue(file.SetEncryptionPassword(UserPassword));
            using var document = PdfDocument.OpenFile(file);

            ClassicAssert.AreEqual(permissions, document.GetUserAccessPermissions());

            // The file returns all the stored bits, a denied action has its bit clear
            int storedBits = file.GetUserAccessPermissions();
            ClassicAssert.AreEqual((int)permissions, storedBits & (int)permissions);
            ClassicAssert.AreEqual(0, storedBits & (int)PdfUserAccessPermissionFlags.ModifyContents);
        }

        [TestCase(PdfUserAccessPermissionFlags.PrintDegraded)]
        [TestCase(PdfUserAccessPermissionFlags.ModifyContents)]
        [TestCase(PdfUserAccessPermissionFlags.CopyAndExtract)]
        [TestCase(PdfUserAccessPermissionFlags.AddAnnotations)]
        [TestCase(PdfUserAccessPermissionFlags.FillForms)]
        [TestCase(PdfUserAccessPermissionFlags.ExtractText)]
        [TestCase(PdfUserAccessPermissionFlags.AssembleDocument)]
        [TestCase(PdfUserAccessPermissionFlags.PrintFaithful)]
        public void EncryptedDocument_GrantsSinglePermission(PdfUserAccessPermissionFlags permission)
        {
            using var stream = PdfInputOutputStream.CreateFromMemory();
            EncryptToStream(SourceDocument, stream, PdfEncryptionAlgorithmType.AES, 256, permission);

            using var file = stream.OpenInitialized();
            using var document = PdfDocument.OpenFile(file);

            ClassicAssert.AreEqual(permission, document.GetUserAccessPermissions());
            ClassicAssert.AreEqual((int)permission, file.GetUserAccessPermissions() & (int)permission);
        }

        [Test]
        public void EncryptedDocument_DefaultPermissionsDenyEverything()
        {
            using var stream = PdfInputOutputStream.CreateFromMemory();
            EncryptToStream(SourceDocument, stream, PdfEncryptionAlgorithmType.AES, 256);

            using var file = stream.OpenInitialized();
            ClassicAssert.IsTrue(file.SetEncryptionPassword(UserPassword));
            using var document = PdfDocument.OpenFile(file);

            ClassicAssert.AreEqual(PdfUserAccessPermissionFlags.None, document.GetUserAccessPermissions());
        }

        [Test]
        public void EncryptionAccess_ReportsWhatUnlockedTheFile()
        {
            using var stream = PdfInputOutputStream.CreateFromMemory();
            EncryptToStream(SourceDocument, stream, PdfEncryptionAlgorithmType.AES, 256);

            using var file = stream.OpenInitialized();
            ClassicAssert.AreEqual(PdfEncryptionAccessType.None, file.EncryptionAccess);

            ClassicAssert.IsTrue(file.SetEncryptionPassword(UserPassword));
            ClassicAssert.AreEqual(PdfEncryptionAccessType.User, file.EncryptionAccess);

            ClassicAssert.IsTrue(file.SetEncryptionPassword(OwnerPassword));
            ClassicAssert.AreEqual(PdfEncryptionAccessType.Owner, file.EncryptionAccess);

            // The access is only raised
            ClassicAssert.IsTrue(file.SetEncryptionPassword(UserPassword));
            ClassicAssert.AreEqual(PdfEncryptionAccessType.Owner, file.EncryptionAccess);
        }

        [Test]
        public void EncryptionAccess_SamePasswordForUserAndOwner_IsOwner()
        {
            using var stream = PdfInputOutputStream.CreateFromMemory();
            using (var source = PdfFile.Open(SourceDocument)) {
                source.Initialize();
                using var document = PdfDocument.OpenFile(source);
                EncryptToStream(document, stream, PdfEncryptionAlgorithmType.AES, 256, UserPassword, UserPassword, PdfUserAccessPermissionFlags.None);
            }

            using var file = stream.OpenInitialized();
            ClassicAssert.IsTrue(file.SetEncryptionPassword(UserPassword));
            ClassicAssert.AreEqual(PdfEncryptionAccessType.Owner, file.EncryptionAccess);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BodyEncoded_SaveAndReopen_PreservesData(bool encrypted)
        {
            byte[] content = Encoding.ASCII.GetBytes("q 1 0 0 1 10 20 cm Q");
            byte[] encoded = content.EncodeFlate();

            using var stream = PdfInputOutputStream.CreateFromMemory();
            using (var source = PdfFile.Open(SourceDocument)) {
                source.Initialize();
                using var document = PdfDocument.OpenFile(source);
                using var page = document.GetPage(1);
                using var contents = PdfPageContents.CreateFromDocument(document);
                page.SetContents(contents);

                using var body = GetContentStream(page);
                using var header = body.Header;
                using var filterKey = PdfNameObject.CreateFromDecodedString("Filter");
                using var filter = PdfNameObject.CreateFromDecodedString("FlateDecode");
                header.Insert(filterKey, filter, true);
                using var encodedBuffer = PdfBuffer.CreateFromData(encoded);
                body.BodyEncoded = encodedBuffer;

                if (encrypted) {
                    EncryptToStream(document, stream, PdfEncryptionAlgorithmType.AES, 256, UserPassword, OwnerPassword, PdfUserAccessPermissionFlags.None);
                } else {
                    using var destination = PdfFile.CreateStream(stream, "plainStream");
                    document.SaveFile(destination);
                }
            }

            using var file = stream.OpenInitialized();
            if (encrypted) {
                ClassicAssert.IsTrue(file.SetEncryptionPassword(UserPassword));
            }

            using var reopened = PdfDocument.OpenFile(file);
            using var reopenedPage = reopened.GetPage(1);
            using var reopenedStream = GetContentStream(reopenedPage);
            using var readRaw = reopenedStream.BodyRaw;
            using var readEncoded = reopenedStream.BodyEncoded;
            using var readBody = reopenedStream.Body;

            // Only the raw body is encrypted
            CollectionAssert.AreEqual(encoded, readEncoded.ToArray());
            CollectionAssert.AreEqual(content, readBody.ToArray());
            if (encrypted) {
                CollectionAssert.AreNotEqual(encoded, readRaw.ToArray());
            } else {
                CollectionAssert.AreEqual(encoded, readRaw.ToArray());
            }
        }

        private static PdfStreamObject GetContentStream(PdfPageObject page)
        {
            using var dictionary = page.BaseObject;
            using var key = PdfNameObject.CreateFromDecodedString("Contents");
            return dictionary.FindAs<PdfStreamObject>(key);
        }

        [Test]
        public void UnencryptedDocument_HasNoPermissions()
        {
            using var file = PdfFile.Open(SourceDocument);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);

            ClassicAssert.AreEqual(PdfEncryptionAccessType.None, file.EncryptionAccess);
            Assert.Throws<PdfInvalidOperationException>(() => file.GetUserAccessPermissions());
            Assert.Throws<PdfInvalidOperationException>(() => document.GetUserAccessPermissions());
        }

        private static void EncryptToStream(string source, PdfInputOutputStream destinationStream, PdfEncryptionAlgorithmType algorithm, int keyLength)
        {
            EncryptToStream(source, destinationStream, algorithm, keyLength, PdfUserAccessPermissionFlags.None);
        }

        private static void EncryptToStream(string source, PdfInputOutputStream destinationStream, PdfEncryptionAlgorithmType algorithm, int keyLength, PdfUserAccessPermissionFlags permissions)
        {
            using var file = PdfFile.Open(source);
            file.Initialize();
            using var document = PdfDocument.OpenFile(file);
            EncryptToStream(document, destinationStream, algorithm, keyLength, UserPassword, OwnerPassword, permissions);
        }

        private static void EncryptToStream(PdfDocument document, PdfInputOutputStream destinationStream, PdfEncryptionAlgorithmType algorithm, int keyLength, string userSecret, string ownerSecret, PdfUserAccessPermissionFlags permissions)
        {
            using var destinationFile = PdfFile.CreateStream(destinationStream, "encryptedStream");

            // The password buffers must stay alive until after the save, since the native
            // settings hold onto them while the document is being written.
            using var userPassword = PdfBuffer.CreateFromData(Encoding.ASCII.GetBytes(userSecret));
            using var ownerPassword = PdfBuffer.CreateFromData(Encoding.ASCII.GetBytes(ownerSecret));

            using var settings = PdfDocumentEncryptionSettings.Create();
            settings.EncryptionAlgorithmType = algorithm;
            settings.KeyLength = keyLength;
            settings.UserPassword = userPassword;
            settings.OwnerPassword = ownerPassword;
            settings.UserAccessPermissions = permissions;

            document.AddEncryption(settings);
            document.SaveFile(destinationFile);
        }
    }
}
