using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RedSharp.Mvvm.Components.Abstracts;
using RedSharp.Mvvm.Components.Utils;

namespace RedSharp.Mvvm.Tests.Utils
{
    public class TypeRelatedCacheTest
    {
        private class BaseType { }

        private class DerivedType : BaseType { }

        /// <summary>
        /// The static constructor of the derived class runs before the one of the base class.
        /// </summary>
        private class TrackingBase : ChangeTrackingObservableObject
        {
            private int _baseValue;

            static TrackingBase() => TrackProperties<TrackingBase>(nameof(BaseValue));

            public int BaseValue
            {
                get => _baseValue;
                set => CompareAndSetValue(ref _baseValue, value);
            }
        }

        private class TrackingDerived : TrackingBase
        {
            private int _derivedValue;

            static TrackingDerived() => TrackProperties<TrackingDerived>(nameof(DerivedValue));

            public int DerivedValue
            {
                get => _derivedValue;
                set => CompareAndSetValue(ref _derivedValue, value);
            }
        }

        //=======================================================================================================//

        [Test]
        public void GetParametersForType_DerivedRegisteredFirst_ContainsBaseParameters()
        {
            // Arrange
            var cache = new TypeRelatedCache<string>();

            // Act
            cache.RegisterParameters(typeof(DerivedType), "derived");
            cache.RegisterParameters(typeof(BaseType), "base");

            // Assert
            Assert.That(cache.GetParametersForType(typeof(DerivedType)), Is.EquivalentTo(new[] { "derived", "base" }));
            Assert.That(cache.GetParametersForType(typeof(BaseType)), Is.EquivalentTo(new[] { "base" }));
        }

        [Test]
        public void GetParametersForType_RegisteredAfterRequest_NewSetComposedOldUnchanged()
        {
            // Arrange
            var cache = new TypeRelatedCache<string>();

            cache.RegisterParameters(typeof(DerivedType), "derived");

            var before = cache.GetParametersForType(typeof(DerivedType));

            // Act
            cache.RegisterParameters(typeof(BaseType), "base");

            var after = cache.GetParametersForType(typeof(DerivedType));

            // Assert
            Assert.That(before, Is.EquivalentTo(new[] { "derived" }));
            Assert.That(after, Is.EquivalentTo(new[] { "derived", "base" }));
        }

        [Test]
        public void GetParametersForType_RequestedTwice_SameSet()
        {
            // Arrange
            var cache = new TypeRelatedCache<string>();

            cache.RegisterParameters(typeof(BaseType), "base");

            // Act
            var first = cache.GetParametersForType(typeof(DerivedType));
            var second = cache.GetParametersForType(typeof(DerivedType));

            // Assert
            Assert.That(second, Is.SameAs(first));
        }

        [Test]
        public void GetParametersForType_ConcurrentRegistrationsAndRequests_AllParametersPresent()
        {
            // Arrange
            var cache = new TypeRelatedCache<int>();

            // Act
            Parallel.For(0, 1000, i =>
            {
                cache.RegisterParameters(i % 2 == 0 ? typeof(BaseType) : typeof(DerivedType), i);
                cache.GetParametersForType(typeof(DerivedType));
            });

            // Assert
            Assert.That(cache.GetParametersForType(typeof(DerivedType)).Count, Is.EqualTo(1000));
            Assert.That(cache.GetParametersForType(typeof(BaseType)).All(item => item % 2 == 0), Is.True);
        }

        private class KeyComparer : IEqualityComparer<(string Key, string Owner)>
        {
            public bool Equals((string Key, string Owner) x, (string Key, string Owner) y) => x.Key == y.Key;

            public int GetHashCode((string Key, string Owner) obj) => obj.Key.GetHashCode();
        }

        [Test]
        public void GetParametersForType_EqualByComparer_DerivedWins()
        {
            // Arrange
            var cache = new TypeRelatedCache<(string Key, string Owner)>(new KeyComparer());

            // Act
            cache.RegisterParameters(typeof(BaseType), ("value", "base"), ("other", "base"));
            cache.RegisterParameters(typeof(DerivedType), ("value", "derived"));

            // Assert
            Assert.That(cache.GetParametersForType(typeof(DerivedType)), Is.EquivalentTo(new[] { ("value", "derived"), ("other", "base") }));
            Assert.That(cache.GetParametersForType(typeof(BaseType)), Is.EquivalentTo(new[] { ("value", "base"), ("other", "base") }));
        }

        [Test]
        public void RegisterParameters_EqualByComparerInSameType_FirstWins()
        {
            // Arrange
            var cache = new TypeRelatedCache<(string Key, string Owner)>(new KeyComparer());

            // Act
            cache.RegisterParameters(typeof(BaseType), ("value", "first"));
            cache.RegisterParameters(typeof(BaseType), ("value", "second"));

            // Assert
            Assert.That(cache.GetParametersForType(typeof(BaseType)), Is.EquivalentTo(new[] { ("value", "first") }));
        }

        [Test]
        public void ChangeTracking_BaseRegisteredInStaticConstructor_TrackedInDerived()
        {
            // Arrange
            var viewModel = new TrackingDerived();

            // Act
            viewModel.BaseValue = 1;

            // Assert
            Assert.That(viewModel.IsChanged, Is.True);
        }
    }
}
