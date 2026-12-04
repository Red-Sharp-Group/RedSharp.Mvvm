using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using RedSharp.Mvvm.Collections.Abstracts;
using RedSharp.Mvvm.Collections.Enums;
using RedSharp.Mvvm.Collections.Helpers;

namespace RedSharp.Mvvm.Collections.Tests.Abstracts
{
    public class NotifyCollectionChangedBaseTest
    {
        /// <summary>
        /// Exposes the protected API of the base class
        /// </summary>
        private class TestCollection : NotifyCollectionChangedBase<TestItem>
        {
            public void Add(TestItem item, int index) => RaiseAdding(item, index);

            public void Remove(TestItem item, int index) => RaiseRemoving(item, index);

            public void Replace(TestItem oldItem, TestItem newItem, int index) => RaiseReplacing(oldItem, newItem, index);

            public void Replace(IEnumerable<TestItem> oldItems, IEnumerable<TestItem> newItems, int index) => RaiseReplacing(oldItems, newItems, index);

            public void Move(TestItem item, int oldIndex, int newIndex) => RaiseMoving(item, oldIndex, newIndex);

            public void Track(TestItem item) => TrackChanges(item);

            public void Track(IEnumerable<TestItem> items) => TrackChanges(items);

            public void Untrack(IEnumerable<TestItem> items) => UntrackChanges(items);
        }

        /// <summary>
        /// Exposes the tracking API for any item type
        /// </summary>
        private class TestCollection<TItem> : NotifyCollectionChangedBase<TItem>
        {
            public void Track(TItem item) => TrackChanges(item);

            public void Track(IEnumerable<TItem> items) => TrackChanges(items);

            public void Untrack(IEnumerable<TItem> items) => UntrackChanges(items);

            public void Move(IEnumerable<TItem> items, int oldIndex, int newIndex) => RaiseMoving(items, oldIndex, newIndex);
        }

        /// <summary>
        /// Counts subscriptions, because a subscription to a boxed copy can't be observed otherwise
        /// </summary>
        private struct TestStruct : INotifyPropertyChanged
        {
            public static int Subscriptions;

            public event PropertyChangedEventHandler PropertyChanged
            {
                add => Subscriptions++;
                remove => Subscriptions--;
            }
        }

        private class TestItem : INotifyPropertyChanging, INotifyPropertyChanged
        {
            public event PropertyChangingEventHandler PropertyChanging;

            public event PropertyChangedEventHandler PropertyChanged;

            public void Change(string property)
            {
                PropertyChanging?.Invoke(this, new PropertyChangingEventArgs(property));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
            }
        }

        //=======================================================================================================//

        [Test]
        public void RaiseAdding_SingleItemWithSubscriber_RaisesAddWithItem()
        {
            // Arrange
            var collection = new TestCollection();
            var item = new TestItem();
            var arguments = default(NotifyCollectionChangedEventArgs);

            collection.CollectionChanged += (sender, value) => arguments = value;

            // Act
            collection.Add(item, 2);

            // Assert
            Assert.That(arguments.Action, Is.EqualTo(NotifyCollectionChangedAction.Add));
            Assert.That(arguments.NewItems, Is.EqualTo(new[] { item }));
            Assert.That(arguments.NewStartingIndex, Is.EqualTo(2));
        }

        [Test]
        public void RaiseRemoving_SingleItemWithSubscriber_RaisesRemoveWithItem()
        {
            // Arrange
            var collection = new TestCollection();
            var item = new TestItem();
            var arguments = default(NotifyCollectionChangedEventArgs);

            collection.CollectionChanged += (sender, value) => arguments = value;

            // Act
            collection.Remove(item, 1);

            // Assert
            Assert.That(arguments.Action, Is.EqualTo(NotifyCollectionChangedAction.Remove));
            Assert.That(arguments.OldItems, Is.EqualTo(new[] { item }));
            Assert.That(arguments.OldStartingIndex, Is.EqualTo(1));
        }

        [Test]
        public void RaiseMoving_SingleItemWithSubscriber_RaisesMoveWithIndexes()
        {
            // Arrange
            var collection = new TestCollection();
            var item = new TestItem();
            var arguments = default(NotifyCollectionChangedEventArgs);

            collection.CollectionChanged += (sender, value) => arguments = value;

            // Act
            collection.Move(item, 1, 3);

            // Assert
            Assert.That(arguments.Action, Is.EqualTo(NotifyCollectionChangedAction.Move));
            Assert.That(arguments.NewItems, Is.EqualTo(new[] { item }));
            Assert.That(arguments.OldStartingIndex, Is.EqualTo(1));
            Assert.That(arguments.NewStartingIndex, Is.EqualTo(3));
        }

        [Test]
        public void RaiseReplacing_SingleItem_OldAndNewItemsAreNotSwapped()
        {
            // Arrange
            var collection = new TestCollection();
            var oldItem = new TestItem();
            var newItem = new TestItem();
            var arguments = default(NotifyCollectionChangedEventArgs);

            collection.CollectionChanged += (sender, value) => arguments = value;

            // Act
            collection.Replace(oldItem, newItem, 0);

            // Assert
            Assert.That(arguments.OldItems[0], Is.SameAs(oldItem));
            Assert.That(arguments.NewItems[0], Is.SameAs(newItem));
        }

        [Test]
        public void RaiseReplacing_Range_OldAndNewItemsAreNotSwapped()
        {
            // Arrange
            var collection = new TestCollection();
            var oldItem = new TestItem();
            var newItem = new TestItem();
            var arguments = default(NotifyCollectionChangedEventArgs);

            collection.CollectionChanged += (sender, value) => arguments = value;

            // Act
            collection.Replace(new[] { oldItem }, new[] { newItem }, 0);

            // Assert
            Assert.That(arguments.OldItems[0], Is.SameAs(oldItem));
            Assert.That(arguments.NewItems[0], Is.SameAs(newItem));
        }

        //=======================================================================================================//

        [Test]
        public void ItemChanging_OnlyItemChangingSubscribed_IsRaised()
        {
            // Arrange
            var collection = new TestCollection();
            var item = new TestItem();
            var property = default(string);

            collection.Track(item);
            collection.ItemChanging += (sender, arguments) => property = arguments.PropertyName;

            // Act
            item.Change("Name");

            // Assert
            Assert.That(property, Is.EqualTo("Name"));
        }

        [Test]
        public void ItemChanged_OnlyItemChangedSubscribed_IsRaised()
        {
            // Arrange
            var collection = new TestCollection();
            var item = new TestItem();
            var raisedItem = default(object);

            collection.Track(item);
            collection.ItemChanged += (sender, arguments) => raisedItem = arguments.Item;

            // Act
            item.Change("Name");

            // Assert
            Assert.That(raisedItem, Is.SameAs(item));
        }

        //=======================================================================================================//

        [Test]
        public void CollectionChanged_FirstSubscriberThrows_SecondSubscriberIsCalled()
        {
            // Arrange
            var collection = new TestCollection();
            var secondCalled = false;

            collection.CollectionChanged += (sender, arguments) => throw new InvalidOperationException();
            collection.CollectionChanged += (sender, arguments) => secondCalled = true;

            // Act
            // Assert
            Assert.DoesNotThrow(() => collection.Add(new TestItem(), 0));
            Assert.That(secondCalled, Is.True);
        }

        [Test]
        public void ItemChanged_FirstSubscriberThrows_SecondSubscriberIsCalled()
        {
            // Arrange
            var collection = new TestCollection();
            var item = new TestItem();
            var changingCalled = false;
            var changedCalled = false;

            collection.Track(item);
            collection.ItemChanging += (sender, arguments) => throw new InvalidOperationException();
            collection.ItemChanging += (sender, arguments) => changingCalled = true;
            collection.ItemChanged += (sender, arguments) => throw new InvalidOperationException();
            collection.ItemChanged += (sender, arguments) => changedCalled = true;

            // Act
            // Assert
            Assert.DoesNotThrow(() => item.Change("Name"));
            Assert.That(changingCalled, Is.True);
            Assert.That(changedCalled, Is.True);
        }

        //=======================================================================================================//

        [Test]
        public void TrackChanges_LazySequence_EnumeratedOnce()
        {
            // Arrange
            var collection = new TestCollection();
            var created = new List<TestItem>();
            var items = Enumerable.Range(0, 3).Select(_ =>
            {
                var item = new TestItem();

                created.Add(item);

                return item;
            });

            // Act
            collection.Track(items);

            // Assert
            Assert.That(created, Has.Count.EqualTo(3));
        }

        [Test]
        public void TrackChanges_Items_BothEventsAreTracked()
        {
            // Arrange
            var collection = new TestCollection();
            var items = new[] { new TestItem(), new TestItem() };
            var changing = 0;
            var changed = 0;

            collection.ItemChanging += (sender, arguments) => changing++;
            collection.ItemChanged += (sender, arguments) => changed++;

            // Act
            collection.Track(items);

            foreach (var item in items)
                item.Change("Name");

            // Assert
            Assert.That(changing, Is.EqualTo(2));
            Assert.That(changed, Is.EqualTo(2));
        }

        [Test]
        public void UntrackChanges_Items_NoEventsAfterUntracking()
        {
            // Arrange
            var collection = new TestCollection();
            var items = new[] { new TestItem(), new TestItem() };
            var raised = 0;

            collection.ItemChanging += (sender, arguments) => raised++;
            collection.ItemChanged += (sender, arguments) => raised++;
            collection.Track(items);

            // Act
            collection.Untrack(items);

            foreach (var item in items)
                item.Change("Name");

            // Assert
            Assert.That(raised, Is.Zero);
        }

        //=======================================================================================================//

        [Test]
        public void TrackChanges_ObjectCollectionWithNotifyingItem_ItemChangesAreRaised()
        {
            // Arrange
            var collection = new TestCollection<object>();
            var item = new TestItem();
            var changing = 0;
            var changed = 0;

            collection.ItemChanging += (sender, arguments) => changing++;
            collection.ItemChanged += (sender, arguments) => changed++;

            // Act
            collection.Track(item);
            item.Change("Name");

            // Assert
            Assert.That(changing, Is.EqualTo(1));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void TrackChanges_MixedItems_OnlyNotifyingItemsAreTracked()
        {
            // Arrange
            var collection = new TestCollection<object>();
            var item = new TestItem();
            var items = new object[] { new object(), item, "text", null };
            var raisedItems = new List<object>();

            collection.ItemChanged += (sender, arguments) => raisedItems.Add(arguments.Item);

            // Act
            // Assert
            Assert.DoesNotThrow(() => collection.Track(items));

            item.Change("Name");

            Assert.That(raisedItems, Is.EqualTo(new[] { item }));
            Assert.DoesNotThrow(() => collection.Untrack(items));
        }

        /// <remarks>
        /// The events are applied one by one to the original state, the result has to be the moved block.
        /// </remarks>
        [TestCase(1, 3, "a d e b c")]
        [TestCase(3, 1, "a d e b c")]
        public void RaiseMoving_RangeInSingleMode_EventsLeadToMovedBlock(int oldIndex, int newIndex, string expected)
        {
            // Arrange
            var originalMode = SupportOptions.RangeNotificationMode;
            var state = new List<object> { "a", "b", "c", "d", "e" };
            var collection = new TestCollection<string>();

            // moving forward takes "b c" from 1 to 3, moving back takes "d e" from 3 to 1
            var block = state.Skip(oldIndex).Take(2).Cast<string>().ToArray();

            collection.CollectionChanged += (sender, arguments) =>
            {
                Assert.That(state[arguments.OldStartingIndex], Is.EqualTo(arguments.NewItems[0]));

                state.RemoveAt(arguments.OldStartingIndex);
                state.Insert(arguments.NewStartingIndex, arguments.NewItems[0]);
            };

            SupportOptions.RangeNotificationMode = RangeNotificationMode.Single;

            try
            {
                // Act
                collection.Move(block, oldIndex, newIndex);
            }
            finally
            {
                SupportOptions.RangeNotificationMode = originalMode;
            }

            // Assert
            Assert.That(string.Join(" ", state), Is.EqualTo(expected));
        }

        [Test]
        public void TrackChanges_NotifyingStruct_IsIgnored()
        {
            // Arrange
            var collection = new TestCollection<TestStruct>();

            TestStruct.Subscriptions = 0;

            // Act
            collection.Track(new TestStruct());
            collection.Track(new[] { new TestStruct(), new TestStruct() });

            // Assert
            Assert.That(TestStruct.Subscriptions, Is.Zero);
        }
    }
}
