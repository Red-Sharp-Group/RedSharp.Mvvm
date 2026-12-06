using System;
using System.Linq;
using System.Reflection;
using RedSharp.Mvvm.Components.Helpers;

namespace RedSharp.Mvvm.Tests.Utils
{
    public class PropertyAccessorTest
    {
        private class Base
        {
            public virtual int Value { get; set; }

            public int Plain { get; set; }

            public int ReadOnly => 1;

            public int PrivateSet { get; private set; }
        }

        private class GetterOnlyOverride : Base
        {
            public int Stored;

            public override int Value => Stored;
        }

        private class SetterOverride : Base
        {
            public int Stored;

            public override int Value { set => Stored = value; }
        }

        /// <summary>
        /// Overrides only the setter in the middle, the getter only at the end.
        /// </summary>
        private class LastGetterOverride : SetterOverride
        {
            public override int Value => Stored + 100;
        }

        private class Hiding : Base
        {
            public new string Plain => "hidden";
        }

        private class Mixed : Base
        {
            public int Own { get; set; }

            private int Private { get; set; }

            public int GetOnly => 1;

            public int SetOnly { set { } }

            public static int Static { get; set; }

            public int this[int index] { get => index; set { } }
        }

        private class FullOverride : Base
        {
            public override int Value { get; set; }
        }

        private struct Structure
        {
            public int Value { get; set; }
        }

        //=======================================================================================================//

        [Test]
        public void IsCompatible_VariousProperties_OnlyReadWriteInstanceWithoutIndex()
        {
            // Arrange
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            bool Check(Type type, string name) => PropertyAccessorHelper.IsCompatible(type.GetProperty(name, flags));

            // Act, Assert
            Assert.That(Check(typeof(Mixed), "Own"), Is.True);
            Assert.That(Check(typeof(Mixed), "Private"), Is.True);
            Assert.That(Check(typeof(Base), nameof(Base.PrivateSet)), Is.True);
            Assert.That(Check(typeof(Mixed), "GetOnly"), Is.False);
            Assert.That(Check(typeof(Mixed), "SetOnly"), Is.False);
            Assert.That(Check(typeof(Mixed), "Static"), Is.False);
            Assert.That(Check(typeof(Mixed), "Item"), Is.False);
            Assert.That(Check(typeof(Structure), "Value"), Is.False);
            Assert.That(Check(typeof(GetterOnlyOverride), "Value"), Is.False);
        }

        [Test]
        public void GetCompatibleProperties_DerivedType_OnlyOwnCompatible()
        {
            // Act
            var properties = PropertyAccessorHelper.GetCompatibleProperties(typeof(Mixed));

            // Assert
            Assert.That(properties.Select(item => item.Name), Is.EquivalentTo(new[] { "Own", "Private" }));
        }

        [Test]
        public void GetCompatibleProperties_IncludeBase_DerivedWinsByName()
        {
            // Act
            var properties = PropertyAccessorHelper.GetCompatibleProperties(typeof(Mixed), includeBase: true);

            // Assert
            Assert.That(properties.Select(item => item.Name), Is.EquivalentTo(new[] { "Own", "Private", nameof(Base.Value), nameof(Base.Plain), nameof(Base.PrivateSet) }));
            Assert.That(properties.Take(2).Select(item => item.DeclaringType), Is.All.EqualTo(typeof(Mixed)));
        }

        [Test]
        public void GetCompatibleProperties_IncludeBaseWithGetterOnlyOverride_BasePropertyTaken()
        {
            // Act
            var properties = PropertyAccessorHelper.GetCompatibleProperties(typeof(GetterOnlyOverride), includeBase: true);
            var value = properties.Single(item => item.Name == nameof(Base.Value));

            // Assert
            Assert.That(value.DeclaringType, Is.EqualTo(typeof(Base)));
        }

        [Test]
        public void GetCompatibleProperties_IncludeBaseWithOverride_TakenOnce()
        {
            // Act
            var properties = PropertyAccessorHelper.GetCompatibleProperties(typeof(FullOverride), includeBase: true);

            // Assert
            Assert.That(properties.Count(item => item.Name == nameof(Base.Value)), Is.EqualTo(1));
            Assert.That(properties.Single(item => item.Name == nameof(Base.Value)).DeclaringType, Is.EqualTo(typeof(FullOverride)));
        }

        [Test]
        public void CreateAccessors_Names_InOrderWithoutDuplicates()
        {
            // Act
            var accessors = PropertyAccessorHelper.CreateAccessors(typeof(Mixed), new[] { nameof(Base.Plain), "Own", "Own" }, includeBase: true);

            // Assert
            Assert.That(accessors.Select(item => item.Name), Is.EqualTo(new[] { nameof(Base.Plain), "Own" }));
        }

        [TestCase("Missing")]
        [TestCase("own")]
        [TestCase("GetOnly")]
        [TestCase("Item")]
        [TestCase(nameof(Base.Plain))]
        public void CreateAccessors_UnknownOrIncompatibleName_Throws(string name)
        {
            // Act, Assert: Plain is declared by the base type, not found without includeBase
            Assert.That(() => PropertyAccessorHelper.CreateAccessors(typeof(Mixed), new[] { name }), Throws.ArgumentException);
        }

        [Test]
        public void GetCompatibleProperties_CreatedAccessors_Work()
        {
            // Arrange
            var obj = new Base();

            // Act
            var accessors = PropertyAccessorHelper.GetCompatibleProperties(typeof(Base))
                                                  .Select(PropertyAccessorHelper.CreateForPropertyInfo)
                                                  .ToArray();

            foreach (var accessor in accessors)
                accessor.Set(obj, 3);

            // Assert
            Assert.That(accessors.Select(item => item.Name), Is.EquivalentTo(new[] { nameof(Base.Value), nameof(Base.Plain), nameof(Base.PrivateSet) }));
            Assert.That(obj.Value + obj.Plain + obj.PrivateSet, Is.EqualTo(9));
        }

        [Test]
        public void CreateForPropertyInfo_ReadWrite_GetsAndSets()
        {
            // Arrange
            var accessor = PropertyAccessorHelper.CreateForPropertyInfo(typeof(Base).GetProperty(nameof(Base.Plain)));
            var obj = new Base();

            // Act
            accessor.Set(obj, 5);

            // Assert
            Assert.That(accessor.IsReadOnly, Is.False);
            Assert.That(obj.Plain, Is.EqualTo(5));
            Assert.That(accessor.Get(obj), Is.EqualTo(5));
        }

        [Test]
        public void CreateForPropertyInfo_ReadOnly_SetThrows()
        {
            // Arrange
            var accessor = PropertyAccessorHelper.CreateForPropertyInfo(typeof(Base).GetProperty(nameof(Base.ReadOnly)));

            // Act, Assert
            Assert.That(accessor.IsReadOnly, Is.True);
            Assert.That(() => accessor.Set(new Base(), 1), Throws.TypeOf<NotSupportedException>());
        }

        [Test]
        public void CreateForPropertyInfo_PrivateSetter_Writable()
        {
            // Arrange
            var accessor = PropertyAccessorHelper.CreateForPropertyInfo(typeof(Base).GetProperty(nameof(Base.PrivateSet)));
            var obj = new Base();

            // Act
            accessor.Set(obj, 7);

            // Assert
            Assert.That(obj.PrivateSet, Is.EqualTo(7));
        }

        [Test]
        public void CreateForPropertyInfo_GetterOnlyOverride_SetterTakenFromBase()
        {
            // Arrange
            var accessor = PropertyAccessorHelper.CreateForPropertyInfo(typeof(GetterOnlyOverride).GetProperty(nameof(Base.Value)));
            var obj = new GetterOnlyOverride { Stored = 3 };

            // Act
            accessor.Set(obj, 5);

            // Assert
            Assert.That(accessor.IsReadOnly, Is.False);
            Assert.That(accessor.Get(obj), Is.EqualTo(3));
            Assert.That(((Base)obj).Value, Is.EqualTo(3));
        }

        [Test]
        public void CreateForPropertyInfo_SetterOnlyOverride_GetterTakenFromBase()
        {
            // Arrange
            var accessor = PropertyAccessorHelper.CreateForPropertyInfo(typeof(SetterOverride).GetProperty(nameof(Base.Value)));
            var obj = new SetterOverride();

            // Act
            accessor.Set(obj, 5);

            // Assert
            Assert.That(obj.Stored, Is.EqualTo(5));
            Assert.That(accessor.Get(obj), Is.EqualTo(0));
        }

        [Test]
        public void CreateForPropertyInfo_OverridesInChain_MostDerivedCalled()
        {
            // Arrange
            var accessor = PropertyAccessorHelper.CreateForPropertyInfo(typeof(LastGetterOverride).GetProperty(nameof(Base.Value)));
            var obj = new LastGetterOverride();

            // Act
            accessor.Set(obj, 5);

            // Assert
            Assert.That(obj.Stored, Is.EqualTo(5));
            Assert.That(accessor.Get(obj), Is.EqualTo(105));
        }

        [Test]
        public void CreateForPropertyInfo_HidingProperty_StaysReadOnly()
        {
            // Arrange
            var property = typeof(Hiding).GetProperty(nameof(Hiding.Plain), typeof(string));

            // Act
            var accessor = PropertyAccessorHelper.CreateForPropertyInfo(property);

            // Assert
            Assert.That(accessor.IsReadOnly, Is.True);
            Assert.That(accessor.Get(new Hiding()), Is.EqualTo("hidden"));
        }

        [Test]
        public void CreateForPropertyInfo_InheritedReflectedFromDerived_Works()
        {
            // Arrange
            var accessor = PropertyAccessorHelper.CreateForPropertyInfo(typeof(GetterOnlyOverride).GetProperty(nameof(Base.ReadOnly)));

            // Act, Assert
            Assert.That(accessor.IsReadOnly, Is.True);
            Assert.That(accessor.Get(new GetterOnlyOverride()), Is.EqualTo(1));
        }
    }
}
