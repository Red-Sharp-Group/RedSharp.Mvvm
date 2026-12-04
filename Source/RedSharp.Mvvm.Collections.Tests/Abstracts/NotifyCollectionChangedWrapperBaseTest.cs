using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using RedSharp.Mvvm.Collections.Abstracts;
using RedSharp.Mvvm.Collections.Wrappers;

namespace RedSharp.Mvvm.Collections.Tests.Abstracts
{
    public class NotifyCollectionChangedWrapperBaseTest
    {
        /// <summary>
        /// The simplest derived collection: mirrors the associated collection.
        /// </summary>
        private class MirrorCollection : NotifyCollectionChangedWrapperBase<int, int>
        {
            public List<int> Items { get; } = new List<int>();

            public void Associate(IEnumerable<int> collection) => AssociateCollection(collection);

            protected override void InternalAddItems(CollectionWrapper<int> items, int startIndex)
            {
                if (startIndex == -1)
                    Items.AddRange(items);
                else
                    Items.InsertRange(startIndex, items);
            }

            protected override void InternalReplaceItems(CollectionWrapper<int> oldItems, CollectionWrapper<int> newItems, int startIndex)
            {
                InternalRemoveItems(oldItems, startIndex);
                InternalAddItems(newItems, startIndex);
            }

            protected override void InternalMoveItems(CollectionWrapper<int> items, int oldStartIndex, int newStartIndex)
            {
                InternalRemoveItems(items, oldStartIndex);
                InternalAddItems(items, newStartIndex);
            }

            protected override void InternalRemoveItems(CollectionWrapper<int> items, int startIndex)
            {
                if (startIndex == -1)
                    foreach (var item in items)
                        Items.Remove(item);
                else
                    Items.RemoveRange(startIndex, items.Count);
            }

            protected override void InternalClearItems() => Items.Clear();
        }

        /// <summary>
        /// Raises Reset with content, as range collections do.
        /// </summary>
        private class RangeCollection : ObservableCollection<int>
        {
            public void AddRangeWithReset(IEnumerable<int> items)
            {
                foreach (var item in items)
                    Items.Add(item);

                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }

        /// <summary>
        /// A non-generic collection with a disposable enumerator.
        /// </summary>
        private class DisposableEnumeratorCollection : ICollection
        {
            private class Enumerator : IEnumerator, IDisposable
            {
                private readonly DisposableEnumeratorCollection _owner;

                public Enumerator(DisposableEnumeratorCollection owner) => _owner = owner;

                public object Current => 1;

                public bool MoveNext() => false;

                public void Reset()
                { }

                public void Dispose() => _owner.IsDisposed = true;
            }

            public bool IsDisposed { get; private set; }

            public int Count => 0;

            public bool IsSynchronized => false;

            public object SyncRoot => this;

            public void CopyTo(Array array, int index)
            { }

            public IEnumerator GetEnumerator() => new Enumerator(this);
        }

        //=======================================================================================================//

        [Test]
        public void Associate_FilledCollection_ItemsAreMirrored()
        {
            // Arrange
            var source = new ObservableListWrapper<int>() { 1, 2, 3 };
            var mirror = new MirrorCollection();

            // Act
            mirror.Associate(source);

            // Assert
            Assert.That(mirror.Items, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void OnCollectionChanged_Remove_ItemIsRemoved()
        {
            // Arrange
            var source = new ObservableListWrapper<int>() { 1, 2, 3 };
            var mirror = new MirrorCollection();

            mirror.Associate(source);

            // Act
            source.RemoveAt(1);

            // Assert
            Assert.That(mirror.Items, Is.EqualTo(new[] { 1, 3 }));
        }

        [Test]
        public void OnCollectionChanged_ResetWithContent_ItemsAreReadAgain()
        {
            // Arrange
            var source = new RangeCollection() { 1 };
            var mirror = new MirrorCollection();

            mirror.Associate(source);

            // Act
            source.AddRangeWithReset(new[] { 2, 3 });

            // Assert
            Assert.That(mirror.Items, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void OnCollectionChanged_Clear_ItemsAreCleared()
        {
            // Arrange
            var source = new ObservableCollection<int>() { 1, 2 };
            var mirror = new MirrorCollection();

            mirror.Associate(source);

            // Act
            source.Clear();

            // Assert
            Assert.That(mirror.Items, Is.Empty);
        }

        //=======================================================================================================//

        [Test]
        public void CollectionWrapper_Default_IsEmpty()
        {
            // Arrange
            var wrapper = default(MirrorCollection.CollectionWrapper<int>);

            // Act
            // Assert
            Assert.That(wrapper.Count, Is.Zero);
            Assert.That(wrapper.ToList(), Is.Empty);
        }

        [Test]
        public void CollectionWrapper_ObjectArray_ItemsAreCast()
        {
            // Arrange
            var wrapper = new MirrorCollection.CollectionWrapper<int>(new object[] { 1, 2 });

            // Act
            // Assert
            Assert.That(wrapper.Count, Is.EqualTo(2));
            Assert.That(wrapper.ToList(), Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void CollectionWrapper_DisposableNonGenericEnumerator_IsDisposed()
        {
            // Arrange
            var collection = new DisposableEnumeratorCollection();
            var wrapper = new MirrorCollection.CollectionWrapper<int>(collection);

            // Act
            foreach (var _ in wrapper)
            { }

            // Assert
            Assert.That(collection.IsDisposed, Is.True);
        }
    }
}
