using System;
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
    public class ObservableSetWrapperTest
    {
        private class TestItem : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;

            public void Change() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Name"));
        }

        //=======================================================================================================//

        [Test]
        public void Remove_ExistingItem_RemovedAndRaised()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1, 2 };
            var replayer = new NotificationReplayer(set);

            // Act
            var result = set.Remove(1);

            // Assert
            Assert.That(result, Is.True);
            Assert.That(set, Is.EqualTo(new[] { 2 }));
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 2 }));
        }

        [Test]
        public void Remove_AbsentItem_FalseAndNoNotifications()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1 };
            var replayer = new NotificationReplayer(set);
            var changing = 0;

            set.PropertyChanging += (sender, arguments) => changing++;

            // Act
            var result = set.Remove(5);

            // Assert
            Assert.That(result, Is.False);
            Assert.That(replayer.Events, Is.Empty);
            Assert.That(changing, Is.Zero);
        }

        [Test]
        public void RemoveRange_Items_RaisesRemove()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1, 2, 3 };
            var replayer = new NotificationReplayer(set);

            // Act
            set.RemoveRange(new[] { 1, 3 });

            // Assert
            Assert.That(replayer.Events.All(item => item.Action == NotifyCollectionChangedAction.Remove), Is.True);
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 2 }));
        }

        [Test]
        public void Add_Duplicate_ReturnsFalse()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1 };

            // Act
            // Assert
            Assert.That(set.Add(2), Is.True);
            Assert.That(set.Add(2), Is.False);
            Assert.That(set, Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void AddAsCollection_Duplicate_Ignored()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1 };
            var replayer = new NotificationReplayer(set);

            // Act
            ((ICollection<int>)set).Add(1);

            // Assert
            Assert.That(replayer.Events, Is.Empty);
        }

        //=======================================================================================================//

        [Test]
        public void UnionWith_DuplicatesInOther_RaisedAndTrackedOnce()
        {
            // Arrange
            var item = new TestItem();
            var set = new ObservableSetWrapper<TestItem>();
            var replayer = new NotificationReplayer(set);
            var changed = 0;

            set.ItemChanged += (sender, arguments) => changed++;

            // Act
            set.UnionWith(new[] { item, item });
            item.Change();

            // Assert
            Assert.That(replayer.Items, Is.EqualTo(new object[] { item }));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void IntersectWith_Other_RemovedAreRaisedAndUntracked()
        {
            // Arrange
            var kept = new TestItem();
            var removed = new TestItem();
            var set = new ObservableSetWrapper<TestItem>() { removed, kept };
            var replayer = new NotificationReplayer(set);
            var changed = 0;

            set.ItemChanged += (sender, arguments) => changed++;

            // Act
            set.IntersectWith(new[] { kept, new TestItem() });
            removed.Change();

            // Assert
            Assert.That(set, Is.EqualTo(new[] { kept }));
            Assert.That(replayer.Items, Is.EqualTo(new object[] { kept }));
            Assert.That(changed, Is.Zero);
        }

        [Test]
        public void SymmetricExceptWith_DuplicatesInOther_TreatedAsSet()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1, 2, 3 };
            var replayer = new NotificationReplayer(set);

            // Act
            set.SymmetricExceptWith(new[] { 2, 2, 4, 4 });

            // Assert
            Assert.That(set, Is.EqualTo(new[] { 1, 3, 4 }));
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 1, 3, 4 }));
        }

        [Test]
        public void SymmetricExceptWith_EmptySet_ItemsAreAdded()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>();
            var replayer = new NotificationReplayer(set);

            // Act
            set.SymmetricExceptWith(new[] { 1, 1, 2 });

            // Assert
            Assert.That(set, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 1, 2 }));
        }

        [Test]
        public void SetOperations_ItselfAsOther_SameAsHashSet()
        {
            // Arrange
            var intersected = new ObservableSetWrapper<int>() { 1, 2 };
            var excepted = new ObservableSetWrapper<int>() { 1, 2 };
            var symmetric = new ObservableSetWrapper<int>() { 1, 2 };

            // Act
            intersected.IntersectWith(intersected);
            excepted.ExceptWith(excepted);
            symmetric.SymmetricExceptWith(symmetric);

            // Assert
            Assert.That(intersected, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(excepted, Is.Empty);
            Assert.That(symmetric, Is.Empty);
        }

        [TestCase(RangeNotificationMode.Package)]
        [TestCase(RangeNotificationMode.Single)]
        [TestCase(RangeNotificationMode.Reset)]
        public void SetOperations_AnyMode_ReplayedCopyIsEqual(RangeNotificationMode mode)
        {
            // Arrange
            var originalMode = SupportOptions.RangeNotificationMode;
            var set = new ObservableSetWrapper<int>() { 1, 2, 3, 4 };
            var replayer = new NotificationReplayer(set);

            SupportOptions.RangeNotificationMode = mode;

            try
            {
                // Act
                set.UnionWith(new[] { 5, 6 });
                set.IntersectWith(new[] { 1, 3, 5, 6, 7 });
                set.SymmetricExceptWith(new[] { 3, 8, 9 });
                set.ExceptWith(new[] { 6 });
            }
            finally
            {
                SupportOptions.RangeNotificationMode = originalMode;
            }

            // Assert
            // the items added by a reset come in the order of the wrapped set, which a hash set does not define
            Assert.That(set, Is.EquivalentTo(new[] { 1, 5, 8, 9 }));
            Assert.That(replayer.Items, Is.EqualTo(set.Cast<object>()));
        }

        [Test]
        public void SetOperations_ReplacedByResult_RaiseCountAndReset()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1, 2, 3 };
            var replayer = new NotificationReplayer(set);
            var countSeenOnChanging = -1;

            set.PropertyChanging += (sender, arguments) =>
            {
                if (arguments.PropertyName == nameof(set.Count))
                    countSeenOnChanging = set.Count;
            };

            // Act
            set.IntersectWith(new[] { 2 });

            // Assert
            Assert.That(replayer.Events.Select(item => item.Action), Is.EqualTo(new[] { NotifyCollectionChangedAction.Reset }));
            Assert.That(countSeenOnChanging, Is.EqualTo(3));
            Assert.That(set.Count, Is.EqualTo(1));
        }

        [Test]
        public void SetOperations_SortedSet_SynchronizedAndReplayed()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>(new SortedSet<int>()) { 5, 1, 3, 2 };
            var replayer = new NotificationReplayer(set);

            // Act
            set.IntersectWith(new[] { 1, 2, 5 });
            set.SymmetricExceptWith(new[] { 2, 7, 4 });

            // Assert
            // the kept ones in the insertion order, the new ones in the order of the sorted set
            Assert.That(set, Is.EqualTo(new[] { 5, 1, 4, 7 }));
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 5, 1, 4, 7 }));
        }

        [Test]
        public void SetOperations_SortedSetWithComparer_SynchronizedAndReplayed()
        {
            // Arrange
            var internalSet = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var set = new ObservableSetWrapper<string>(internalSet) { "b", "A", "c" };
            var replayer = new NotificationReplayer(set);

            // Act
            set.IntersectWith(new[] { "a", "C" });
            set.SymmetricExceptWith(new[] { "c", "D" });

            // Assert
            // SortedSet.IntersectWith keeps the instances from "other" ("a" instead of "A"), the wrapper follows the set
            Assert.That(internalSet, Is.EqualTo(new[] { "a", "D" }));
            Assert.That(set, Is.EqualTo(new[] { "a", "D" }));
            Assert.That(replayer.Items, Is.EqualTo(new object[] { "a", "D" }));
        }

        [Test]
        public void SetOperations_KeptItems_StayInOrderAndTrackedOnce()
        {
            // Arrange
            var first = new TestItem();
            var second = new TestItem();
            var third = new TestItem();
            var added = new TestItem();
            var set = new ObservableSetWrapper<TestItem>() { first, second, third };
            var changed = new List<object>();

            set.ItemChanged += (sender, arguments) => changed.Add(sender);

            // Act
            set.IntersectWith(new[] { third, first });
            set.SymmetricExceptWith(new[] { added });

            first.Change();
            second.Change();
            third.Change();
            added.Change();

            // Assert
            Assert.That(set, Is.EqualTo(new[] { first, third, added }));
            Assert.That(changed.Count, Is.EqualTo(3));
        }

        [Test]
        public void SetOperations_NothingChanged_NoNotifications()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1, 2 };
            var replayer = new NotificationReplayer(set);

            // Act
            set.IntersectWith(new[] { 1, 2, 3 });
            set.SymmetricExceptWith(new int[0]);

            // Assert
            Assert.That(replayer.Events, Is.Empty);
        }

        [Test]
        public void SetQueries_Other_ForwardedToSet()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>() { 1, 2 };

            // Act
            // Assert
            Assert.That(set.IsSubsetOf(new[] { 1, 2, 3 }), Is.True);
            Assert.That(set.IsProperSupersetOf(new[] { 1 }), Is.True);
            Assert.That(set.Overlaps(new[] { 2, 5 }), Is.True);
            Assert.That(set.SetEquals(new[] { 2, 1 }), Is.True);
        }
    }
}
