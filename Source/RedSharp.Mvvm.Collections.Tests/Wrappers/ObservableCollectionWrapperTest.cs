using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using RedSharp.Mvvm.Collections.Enums;
using RedSharp.Mvvm.Collections.Helpers;
using RedSharp.Mvvm.Collections.Tests.Helpers;
using RedSharp.Mvvm.Collections.Wrappers;

namespace RedSharp.Mvvm.Collections.Tests.Wrappers
{
    public class ObservableCollectionWrapperTest
    {
        private class TestItem : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;

            public void Change() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Name"));
        }

        private class EntityItem : TestItem
        {
            public EntityItem(int id) => Id = id;

            public int Id { get; }

            // equal by id, as entities usually are
            public override bool Equals(object obj) => obj is EntityItem item && item.Id == Id;

            public override int GetHashCode() => Id;
        }

        /// <summary>
        /// A set with its own comparer, unknown to the wrapper.
        /// </summary>
        private class CustomSet : ICollection<string>
        {
            private readonly HashSet<string> _set;

            public CustomSet(IEqualityComparer<string> comparer) => _set = new HashSet<string>(comparer);

            public int Count => _set.Count;

            public bool IsReadOnly => false;

            public void Add(string item) => _set.Add(item);

            public void Clear() => _set.Clear();

            public bool Contains(string item) => _set.Contains(item);

            public void CopyTo(string[] array, int arrayIndex) => _set.CopyTo(array, arrayIndex);

            public bool Remove(string item) => _set.Remove(item);

            public IEnumerator<string> GetEnumerator() => _set.GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => _set.GetEnumerator();
        }

        /// <summary>
        /// All items of the events of the given action, independently of the range notification mode.
        /// </summary>
        private static List<object> CollectItems(ObservableCollectionWrapper<TestItem> collection, NotifyCollectionChangedAction action, out List<NotifyCollectionChangedEventArgs> events)
        {
            var items = new List<object>();
            var raised = new List<NotifyCollectionChangedEventArgs>();

            collection.CollectionChanged += (sender, arguments) =>
            {
                raised.Add(arguments);

                if (arguments.Action == action)
                    items.AddRange((action == NotifyCollectionChangedAction.Remove ? arguments.OldItems : arguments.NewItems).Cast<object>());
            };

            events = raised;

            return items;
        }

        //=======================================================================================================//

        [Test]
        public void RemoveRange_Items_RaisesRemove()
        {
            // Arrange
            var first = new TestItem();
            var second = new TestItem();
            var collection = new ObservableCollectionWrapper<TestItem>(new List<TestItem>() { first, second });
            var removed = CollectItems(collection, NotifyCollectionChangedAction.Remove, out var events);

            // Act
            collection.RemoveRange(new[] { first, second });

            // Assert
            Assert.That(events.All(item => item.Action == NotifyCollectionChangedAction.Remove), Is.True);
            Assert.That(removed, Is.EquivalentTo(new[] { first, second }));
            Assert.That(collection, Is.Empty);
        }

        [Test]
        public void RemoveRange_NothingFound_NoNotifications()
        {
            // Arrange
            var collection = new ObservableCollectionWrapper<TestItem>(new List<TestItem>() { new TestItem() });
            var changing = 0;

            collection.PropertyChanging += (sender, arguments) => changing++;

            // Act
            collection.RemoveRange(new[] { new TestItem() });

            // Assert
            Assert.That(changing, Is.Zero);
        }

        //=======================================================================================================//

        [Test]
        public void Add_DuplicateInSet_NotRaisedAndNotTrackedTwice()
        {
            // Arrange
            var item = new TestItem();
            var collection = new ObservableCollectionWrapper<TestItem>(new HashSet<TestItem>());
            var added = CollectItems(collection, NotifyCollectionChangedAction.Add, out _);
            var changed = 0;

            collection.ItemChanged += (sender, arguments) => changed++;

            // Act
            collection.Add(item);
            collection.Add(item);
            item.Change();

            // Assert
            Assert.That(added, Is.EqualTo(new[] { item }));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void AddRange_DuplicatesInSet_OnlyAddedItemsRaised()
        {
            // Arrange
            var existing = new TestItem();
            var fresh = new TestItem();
            var collection = new ObservableCollectionWrapper<TestItem>(new HashSet<TestItem>() { existing });
            var added = CollectItems(collection, NotifyCollectionChangedAction.Add, out _);

            // Act
            collection.AddRange(new[] { existing, fresh, fresh });

            // Assert
            Assert.That(added, Is.EqualTo(new[] { fresh }));
        }

        [Test]
        public void AddRange_LazySequence_SameInstancesAreStoredAndRaised()
        {
            // Arrange
            var collection = new ObservableCollectionWrapper<TestItem>(new List<TestItem>());
            var added = CollectItems(collection, NotifyCollectionChangedAction.Add, out _);

            // Act
            collection.AddRange(Enumerable.Range(0, 2).Select(_ => new TestItem()));

            // Assert
            Assert.That(added, Is.EqualTo(collection.Cast<object>()));
        }

        [Test]
        public void AddRange_ItselfAsItems_ItemsAreDoubled()
        {
            // Arrange
            var item = new TestItem();
            var collection = new ObservableCollectionWrapper<TestItem>(new List<TestItem>() { item });

            // Act
            collection.AddRange(collection);

            // Assert
            Assert.That(collection, Is.EqualTo(new[] { item, item }));
        }

        //=======================================================================================================//

        [TestCase(RangeNotificationMode.Package)]
        [TestCase(RangeNotificationMode.Single)]
        [TestCase(RangeNotificationMode.Reset)]
        public void Operations_AnyMode_ReplayedCopyIsEqual(RangeNotificationMode mode)
        {
            // Arrange
            var originalMode = SupportOptions.RangeNotificationMode;
            var collection = new ObservableCollectionWrapper<int>(new HashSet<int>() { 1, 2 });
            var replayer = new NotificationReplayer(collection);

            SupportOptions.RangeNotificationMode = mode;

            try
            {
                // Act
                collection.AddRange(new[] { 3, 4, 5 });
                collection.Remove(2);
                collection.Add(6);
                collection.RemoveRange(new[] { 5, 1 });
            }
            finally
            {
                SupportOptions.RangeNotificationMode = originalMode;
            }

            // Assert
            Assert.That(replayer.Items, Is.EqualTo(collection.Cast<object>()));
            Assert.That(collection, Is.EqualTo(new[] { 3, 4, 6 }));
        }

        [Test]
        public void Enumeration_SetInside_InsertionOrder()
        {
            // Arrange
            var collection = new ObservableCollectionWrapper<int>(new HashSet<int>() { 1, 2, 3 });

            // Act
            // the freed slot of the hash set is reused, so the set itself would enumerate 4 before 3
            collection.Remove(2);
            collection.Add(4);

            // Assert
            Assert.That(collection, Is.EqualTo(new[] { 1, 3, 4 }));
            Assert.That(((IList)collection)[2], Is.EqualTo(4));
        }

        [Test]
        public void Remove_SetWithComparer_StoredItemIsRemovedWithIndex()
        {
            // Arrange
            var collection = new ObservableCollectionWrapper<string>(new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "a", "b" });
            var replayer = new NotificationReplayer(collection);

            // Act
            collection.Remove("B");

            // Assert
            Assert.That(replayer.Events[0].OldItems[0], Is.EqualTo("b"));
            Assert.That(replayer.Events[0].OldStartingIndex, Is.EqualTo(1));
            Assert.That(collection, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void Remove_UnknownComparer_ResetAndSynchronized()
        {
            // Arrange
            var collection = new ObservableCollectionWrapper<string>(new CustomSet(StringComparer.OrdinalIgnoreCase) { "a", "b" });
            var replayer = new NotificationReplayer(collection);

            // Act
            collection.Remove("B");

            // Assert
            Assert.That(replayer.Events[0].Action, Is.EqualTo(NotifyCollectionChangedAction.Reset));
            Assert.That(collection, Is.EqualTo(new[] { "a" }));
            Assert.That(replayer.Items, Is.EqualTo(new object[] { "a" }));
        }

        [Test]
        public void Remove_UnknownComparerPassed_StoredItemIsRemovedWithIndex()
        {
            // Arrange
            var collection = new ObservableCollectionWrapper<string>(new CustomSet(StringComparer.OrdinalIgnoreCase) { "a", "b" }, StringComparer.OrdinalIgnoreCase);
            var replayer = new NotificationReplayer(collection);

            // Act
            collection.Remove("B");

            // Assert
            Assert.That(replayer.Events[0].Action, Is.EqualTo(NotifyCollectionChangedAction.Remove));
            Assert.That(replayer.Events[0].OldItems[0], Is.EqualTo("b"));
            Assert.That(replayer.Events[0].OldStartingIndex, Is.EqualTo(1));
        }

        [Test]
        public void Remove_EqualInstance_StoredInstanceIsUntrackedAndRaised()
        {
            // Arrange
            var stored = new EntityItem(1);
            var collection = new ObservableCollectionWrapper<EntityItem>(new List<EntityItem>() { stored });
            var replayer = new NotificationReplayer(collection);
            var changed = 0;

            collection.ItemChanged += (sender, arguments) => changed++;

            // Act
            collection.Remove(new EntityItem(1));
            stored.Change();

            // Assert
            Assert.That(changed, Is.Zero);
            Assert.That(replayer.Events[0].OldItems[0], Is.SameAs(stored));
        }

        [Test]
        public void NonGenericList_Reading_FromInsertionOrder()
        {
            // Arrange
            IList collection = new ObservableCollectionWrapper<string>(new HashSet<string>() { "a", "b" });

            // Act
            // Assert
            Assert.That(collection.IsReadOnly, Is.True);
            Assert.That(collection[1], Is.EqualTo("b"));
            Assert.That(collection.IndexOf("b"), Is.EqualTo(1));
            Assert.That(collection.IndexOf(5), Is.EqualTo(-1));
            Assert.That(collection.Contains("a"), Is.True);
            Assert.That(() => collection.Add("c"), Throws.InstanceOf<NotSupportedException>());
        }

        [Test]
        public void Dictionary_KeysAndValues_FollowTheDictionary()
        {
            // Arrange
            var dictionary = new ObservableDictionaryWrapper<int, string>();
            var keysRaised = 0;

            dictionary.Keys.CollectionChanged += (sender, arguments) => keysRaised++;

            // Act
            dictionary.Add(1, "1");
            dictionary.Add(2, "2");
            dictionary.Remove(1);

            // Assert
            Assert.That(dictionary.Keys, Is.EqualTo(new[] { 2 }));
            Assert.That(dictionary.Values, Is.EqualTo(new[] { "2" }));
            Assert.That(keysRaised, Is.EqualTo(3));
        }

        [Test]
        public void RemoveRange_ItselfAsItems_CollectionIsEmpty()
        {
            // Arrange
            var collection = new ObservableCollectionWrapper<TestItem>(new List<TestItem>() { new TestItem(), new TestItem() });

            // Act
            collection.RemoveRange(collection);

            // Assert
            Assert.That(collection, Is.Empty);
        }
    }
}
