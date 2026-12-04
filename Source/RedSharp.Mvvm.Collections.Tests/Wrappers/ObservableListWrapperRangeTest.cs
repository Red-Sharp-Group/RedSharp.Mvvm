using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using RedSharp.Mvvm.Collections.Enums;
using RedSharp.Mvvm.Collections.Helpers;
using RedSharp.Mvvm.Collections.Tests.Helpers;
using RedSharp.Mvvm.Collections.Wrappers;

namespace RedSharp.Mvvm.Collections.Tests.Wrappers
{
    /// <summary>
    /// The range operations of <see cref="ObservableListWrapper{TItem}"/>,
    /// the events are replayed on a copy to check their items and indexes in every notification mode.
    /// </summary>
    public class ObservableListWrapperRangeTest
    {
        private class TestItem : INotifyPropertyChanged
        {
            public TestItem(int id) => Id = id;

            public int Id { get; }

            public event PropertyChangedEventHandler PropertyChanged;

            public void Change() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Name"));

            // equal by id, as entities usually are
            public override bool Equals(object obj) => obj is TestItem item && item.Id == Id;

            public override int GetHashCode() => Id;
        }

        private RangeNotificationMode _originalMode;

        [SetUp]
        public void SetUp()
        {
            _originalMode = SupportOptions.RangeNotificationMode;
        }

        [TearDown]
        public void TearDown()
        {
            SupportOptions.RangeNotificationMode = _originalMode;
        }

        //=======================================================================================================//

        [TestCase(RangeNotificationMode.Package)]
        [TestCase(RangeNotificationMode.Single)]
        [TestCase(RangeNotificationMode.Reset)]
        public void AddRange_AnyMode_ReplayedCopyIsEqual(RangeNotificationMode mode)
        {
            // Arrange
            SupportOptions.RangeNotificationMode = mode;

            var list = new ObservableListWrapper<int>() { 1, 2 };
            var replayer = new NotificationReplayer(list);

            // Act
            list.AddRange(new[] { 3, 4, 5 });

            // Assert
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 1, 2, 3, 4, 5 }));
        }

        [TestCase(RangeNotificationMode.Package)]
        [TestCase(RangeNotificationMode.Single)]
        [TestCase(RangeNotificationMode.Reset)]
        public void InsertRange_AnyMode_ReplayedCopyIsEqual(RangeNotificationMode mode)
        {
            // Arrange
            SupportOptions.RangeNotificationMode = mode;

            var list = new ObservableListWrapper<int>() { 1, 5 };
            var replayer = new NotificationReplayer(list);

            // Act
            list.InsertRange(1, new[] { 2, 3, 4 });

            // Assert
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 1, 2, 3, 4, 5 }));
        }

        [TestCase(RangeNotificationMode.Package)]
        [TestCase(RangeNotificationMode.Single)]
        [TestCase(RangeNotificationMode.Reset)]
        public void RemoveRangeByIndex_AnyMode_ReplayedCopyIsEqual(RangeNotificationMode mode)
        {
            // Arrange
            SupportOptions.RangeNotificationMode = mode;

            var list = new ObservableListWrapper<int>() { 1, 2, 3, 4, 5 };
            var replayer = new NotificationReplayer(list);

            // Act
            list.RemoveRange(1, 3);

            // Assert
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 1, 5 }));
        }

        [TestCase(RangeNotificationMode.Package)]
        [TestCase(RangeNotificationMode.Single)]
        [TestCase(RangeNotificationMode.Reset)]
        public void RemoveRangeByItems_AnyMode_RaisedPerItemAndReplayedCopyIsEqual(RangeNotificationMode mode)
        {
            // Arrange
            SupportOptions.RangeNotificationMode = mode;

            var list = new ObservableListWrapper<int>() { 1, 2, 3, 4, 5 };
            var replayer = new NotificationReplayer(list);

            // Act
            list.RemoveRange(new[] { 4, 2, 9 });

            // Assert
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 1, 3, 5 }));
            Assert.That(replayer.Events.Select(item => item.Action), Is.EqualTo(new[] { NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Remove }));
        }

        [Test]
        public void AddRange_PackageMode_SingleEvent()
        {
            // Arrange
            SupportOptions.RangeNotificationMode = RangeNotificationMode.Package;

            var list = new ObservableListWrapper<int>();
            var replayer = new NotificationReplayer(list);

            // Act
            list.AddRange(new[] { 1, 2, 3 });

            // Assert
            Assert.That(replayer.Events, Has.Count.EqualTo(1));
            Assert.That(replayer.Events[0].NewStartingIndex, Is.Zero);
        }

        //=======================================================================================================//

        [Test]
        public void AddRange_LazySequence_SameInstancesAreStoredTrackedAndRaised()
        {
            // Arrange
            SupportOptions.RangeNotificationMode = RangeNotificationMode.Package;

            var list = new ObservableListWrapper<TestItem>();
            var replayer = new NotificationReplayer(list);
            var changed = default(object);

            list.ItemChanged += (sender, arguments) => changed = arguments.Item;

            // Act
            list.AddRange(Enumerable.Range(0, 2).Select(id => new TestItem(id)));
            list[1].Change();

            // Assert
            Assert.That(replayer.Events[0].NewItems[1], Is.SameAs(list[1]));
            Assert.That(changed, Is.SameAs(list[1]));
        }

        [Test]
        public void AddRange_ItselfAsItems_ItemsAreDoubled()
        {
            // Arrange
            var list = new ObservableListWrapper<int>() { 1, 2 };

            // Act
            list.AddRange(list);

            // Assert
            Assert.That(list, Is.EqualTo(new[] { 1, 2, 1, 2 }));
        }

        [Test]
        public void RemoveRangeByItems_ItselfAsItems_ListIsEmpty()
        {
            // Arrange
            var list = new ObservableListWrapper<int>() { 1, 2 };

            // Act
            list.RemoveRange(list);

            // Assert
            Assert.That(list, Is.Empty);
        }

        [Test]
        public void RemoveRangeByItems_EqualInstance_StoredInstanceIsUntracked()
        {
            // Arrange
            var stored = new TestItem(1);
            var list = new ObservableListWrapper<TestItem>() { stored };
            var raised = 0;

            list.ItemChanged += (sender, arguments) => raised++;

            // Act
            list.RemoveRange(new[] { new TestItem(1) });
            stored.Change();

            // Assert
            Assert.That(raised, Is.Zero);
        }

        [Test]
        public void RemoveRangeByIndex_NotListInside_ItemsAreRemoved()
        {
            // Arrange
            var list = new ObservableListWrapper<int>(new Collection<int>() { 1, 2, 3, 4 });

            // Act
            list.RemoveRange(1, 2);

            // Assert
            Assert.That(list, Is.EqualTo(new[] { 1, 4 }));
        }

        [Test]
        public void RemoveRangeByIndex_EmptyRangeAtEnd_DoesNotThrow()
        {
            // Arrange
            var list = new ObservableListWrapper<int>();

            // Act
            // Assert
            Assert.DoesNotThrow(() => list.RemoveRange(0, 0));
        }

        [Test]
        public void InsertRange_NotListInside_ItemsAreInsertedInOrder()
        {
            // Arrange
            var list = new ObservableListWrapper<int>(new Collection<int>() { 1, 4 });

            // Act
            list.InsertRange(1, new[] { 2, 3 });

            // Assert
            Assert.That(list, Is.EqualTo(new[] { 1, 2, 3, 4 }));
        }
    }
}
