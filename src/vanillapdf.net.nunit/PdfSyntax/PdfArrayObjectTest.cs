using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.nunit.PdfSyntax
{
    [TestFixture]
    public class PdfArrayObjectTest
    {
        [Test]
        public void TestInterface()
        {
            using var ArrayObject = PdfArrayObject.Create();

            ClassicAssert.AreEqual(0, ArrayObject.Count);

            using PdfNameObject item = PdfNameObject.Create();

            ArrayObject.Add(item);

            int countForeach = 0;
            foreach (var current in ArrayObject) {
                ClassicAssert.NotNull(current);

                countForeach++;
            }

            int countFor = 0;
            for (ulong i = 0; i < ArrayObject.GetSize(); ++i) {
                var current = ArrayObject.GetValue(i);
                ClassicAssert.NotNull(current);

                countFor++;
            }

            ClassicAssert.AreEqual(1, countForeach);
            ClassicAssert.AreEqual(1, countFor);
            ClassicAssert.AreEqual(1, ArrayObject.Count);

            // TODO not working
            //ArrayObject.Remove(item);
            ArrayObject.Remove(0);

            ClassicAssert.AreEqual(0, ArrayObject.Count);
        }

        [Test]
        public void TestStability()
        {
            for (int i = 0; i < OneTimeSetup.STABILITY_REPEAT_COUNT; ++i) {
                PdfArrayObject.Create();
            }

            GC.Collect();
        }

        [Test]
        public void TestInsertBoundaries()
        {
            using var array = PdfArrayObject.Create();
            using var nameObject = PdfNameObject.Create();

            Assert.Throws<ArgumentOutOfRangeException>(() => array.Insert(-1, nameObject));
            Assert.Throws<ArgumentOutOfRangeException>(() => array.Insert(1, nameObject));
            ClassicAssert.AreEqual(0, array.Count);

            // Inserting at Count appends the item
            array.Insert(0, nameObject);
            array.Insert(1, nameObject);
            ClassicAssert.AreEqual(2, array.Count);
        }

        [Test]
        public void Indexer_OutOfRange_Throws()
        {
            using var array = PdfArrayObject.Create();
            using var nameObject = PdfNameObject.Create();
            array.Append(nameObject);

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = array[1]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = array[-1]);
            Assert.Throws<ArgumentOutOfRangeException>(() => array[1] = nameObject);
            Assert.Throws<ArgumentOutOfRangeException>(() => array[-1] = nameObject);

            using var first = array[0];
            ClassicAssert.AreEqual(PdfObjectType.Name, first.GetObjectType());
        }

        [Test]
        public void TestRemoveBoundaries()
        {
            using var ArrayObject = PdfArrayObject.Create();

            bool removed_zero = ArrayObject.Remove(0);
            bool removed_neg = ArrayObject.Remove(OneTimeSetup.PLATFORM_MAXIMUM_VALUE);

            ClassicAssert.IsFalse(removed_zero);
            ClassicAssert.IsFalse(removed_neg);

        }

        [Test]
        public void RemoveAt_OutOfRange_Throws()
        {
            using var array = PdfArrayObject.Create();
            using var nameObject = PdfNameObject.Create();
            array.Append(nameObject);

            Assert.Throws<ArgumentOutOfRangeException>(() => array.RemoveAt(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => array.RemoveAt(-1));
            ClassicAssert.AreEqual(1, array.Count);

            array.RemoveAt(0);
            ClassicAssert.AreEqual(0, array.Count);
        }

        [Test]
        public void GetValueAs_WithRealObject_ReturnsInteger()
        {
            // PDF spec allows integers and reals to be used interchangeably
            // e.g., MediaBox can contain [0 0 612.0 792.0] where 612.0 is a Real
            using var array = PdfArrayObject.Create();
            using var realObject = PdfRealObject.Create();
            realObject.Value = 612.0;
            array.Append(realObject);

            using var integerFromReal = array.GetValueAs<PdfIntegerObject>(0);

            ClassicAssert.IsNotNull(integerFromReal);
            ClassicAssert.AreEqual(612, integerFromReal.IntegerValue);
        }

        [Test]
        public void GetValueAs_WithIntegerObject_ReturnsReal()
        {
            using var array = PdfArrayObject.Create();
            using var integerObject = PdfIntegerObject.Create();
            integerObject.IntegerValue = 612;
            array.Append(integerObject);

            using var realFromInteger = array.GetValueAs<PdfRealObject>(0);

            ClassicAssert.IsNotNull(realFromInteger);
            ClassicAssert.AreEqual(612.0, realFromInteger.Value);
        }

        [Test]
        public void GetValueAs_WithMismatchedType_ThrowsObjectTypeException()
        {
            using var array = PdfArrayObject.Create();
            using var nameObject = PdfNameObject.Create();
            nameObject.Value.StringData = "NotANumber";
            array.Append(nameObject);

            Assert.Throws<PdfObjectTypeException>(() => array.GetValueAs<PdfIntegerObject>(0));
        }

        [Test]
        public void TryGetValueAs_WithRealObject_ReturnsInteger()
        {
            using var array = PdfArrayObject.Create();
            using var realObject = PdfRealObject.Create();
            realObject.Value = 792.0;
            array.Append(realObject);

            bool success = array.TryGetValueAs<PdfIntegerObject>(0, out var integerFromReal);

            ClassicAssert.IsTrue(success, "TryGetValueAs should succeed for Real->Integer conversion");
            ClassicAssert.IsNotNull(integerFromReal);
            ClassicAssert.AreEqual(792, integerFromReal.IntegerValue);
            integerFromReal.Dispose();
        }

        [Test]
        public void DirectStreamIsRejected()
        {
            using var array = PdfArrayObject.Create();
            using var number = PdfIntegerObject.Create();
            array.Append(number);

            // A stream is always an indirect object, only a reference to it can be stored
            using var stream = PdfStreamObject.Create();
            Assert.Throws<PdfParameterValueException>(() => array.Append(stream));
            Assert.Throws<PdfParameterValueException>(() => array.Insert(0UL, stream));
            Assert.Throws<PdfParameterValueException>(() => array.SetValue(0UL, stream));
            ClassicAssert.AreEqual(1, array.GetSize());
        }

        [Test]
        public void TryGetValueAs_WithIntegerObject_ReturnsReal()
        {
            using var array = PdfArrayObject.Create();
            using var integerObject = PdfIntegerObject.Create();
            integerObject.IntegerValue = 792;
            array.Append(integerObject);

            bool success = array.TryGetValueAs<PdfRealObject>(0, out var realFromInteger);

            ClassicAssert.IsTrue(success, "TryGetValueAs should succeed for Integer->Real conversion");
            ClassicAssert.IsNotNull(realFromInteger);
            ClassicAssert.AreEqual(792.0, realFromInteger.Value);
            realFromInteger.Dispose();
        }
    }
}
