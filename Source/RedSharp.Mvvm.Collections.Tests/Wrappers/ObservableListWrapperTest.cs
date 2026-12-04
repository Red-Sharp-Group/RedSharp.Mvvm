using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using RedSharp.Mvvm.Collections.Tests.Helpers;
using RedSharp.Mvvm.Collections.Wrappers;

namespace RedSharp.Mvvm.Collections.Tests.Wrappers
{
    /// <summary>
    /// The single item operations of <see cref="ObservableListWrapper{TItem}"/>.
    /// </summary>
    public class ObservableListWrapperTest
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

        //=======================================================================================================//

        [Test]
        public void Remove_EqualInstance_StoredInstanceIsUntrackedAndRaised()
        {
            // Arrange
            var stored = new TestItem(1);
            var list = new ObservableListWrapper<TestItem>() { stored };
            var replayer = new NotificationReplayer(list);
            var raised = 0;

            list.ItemChanged += (sender, arguments) => raised++;

            // Act
            list.Remove(new TestItem(1));
            stored.Change();

            // Assert
            Assert.That(raised, Is.Zero);
            Assert.That(replayer.Events[0].OldItems[0], Is.SameAs(stored));
        }

        [Test]
        public void Indexer_EqualButAnotherInstance_IsStored()
        {
            // Arrange
            var list = new ObservableListWrapper<TestItem>() { new TestItem(1) };
            var fresh = new TestItem(1);

            // Act
            list[0] = fresh;

            // Assert
            Assert.That(list[0], Is.SameAs(fresh));
        }

        [Test]
        public void Indexer_EqualValue_NoNotification()
        {
            // Arrange
            var list = new ObservableListWrapper<int>() { 1 };
            var replayer = new NotificationReplayer(list);

            // Act
            list[0] = 1;

            // Assert
            Assert.That(replayer.Events, Is.Empty);
        }

        [Test]
        public void Insert_InvalidIndex_ThrowsBeforeNotifications()
        {
            // Arrange
            var list = new ObservableListWrapper<int>() { 1 };
            var changing = 0;

            list.PropertyChanging += (sender, arguments) => changing++;

            // Act
            // Assert
            Assert.That(() => list.Insert(5, 2), Throws.InstanceOf<ArgumentException>());
            Assert.That(changing, Is.Zero);
        }

        [Test]
        public void Add_Item_RaisedWithIndex()
        {
            // Arrange
            var list = new ObservableListWrapper<int>() { 1, 2 };
            var replayer = new NotificationReplayer(list);

            // Act
            list.Add(3);

            // Assert
            Assert.That(replayer.Events[0].NewStartingIndex, Is.EqualTo(2));
            Assert.That(replayer.Items, Is.EqualTo(new object[] { 1, 2, 3 }));
        }

        [Test]
        public void AddAndRemove_Item_CountAndIndexerChanged()
        {
            // Arrange
            var list = new ObservableListWrapper<int>();
            var properties = new List<string>();

            list.PropertyChanged += (sender, arguments) => properties.Add(arguments.PropertyName);

            // Act
            list.Add(1);
            list.RemoveAt(0);

            // Assert
            Assert.That(properties, Is.EqualTo(new[] { "Count", "Item[]", "Count", "Item[]" }));
        }

        //=======================================================================================================//

        [Test]
        public void NonGenericList_Reading_SameAsTyped()
        {
            // Arrange
            IList list = new ObservableListWrapper<string>() { "a", null, "c" };

            // Act
            // Assert
            Assert.That(list.Count, Is.EqualTo(3));
            Assert.That(list[2], Is.EqualTo("c"));
            Assert.That(list.IndexOf("c"), Is.EqualTo(2));
            Assert.That(list.IndexOf(null), Is.EqualTo(1));
            Assert.That(list.Contains("a"), Is.True);
            Assert.That(list.Contains(5), Is.False);
            Assert.That(list.IndexOf(5), Is.EqualTo(-1));
        }

        [Test]
        public void NonGenericList_NullForValueType_NotFound()
        {
            // Arrange
            IList list = new ObservableListWrapper<int>() { 0 };

            // Act
            // Assert
            Assert.That(list.Contains(null), Is.False);
            Assert.That(list.IndexOf(null), Is.EqualTo(-1));
        }

        [Test]
        public void NonGenericList_Modifying_ThrowsAndReportsReadOnly()
        {
            // Arrange
            IList list = new ObservableListWrapper<int>() { 1 };

            // Act
            // Assert
            Assert.That(list.IsReadOnly, Is.True);
            Assert.That(list.IsFixedSize, Is.True);
            Assert.That(() => list.Add(2), Throws.InstanceOf<NotSupportedException>());
            Assert.That(() => list.Insert(0, 2), Throws.InstanceOf<NotSupportedException>());
            Assert.That(() => list.Remove(1), Throws.InstanceOf<NotSupportedException>());
            Assert.That(() => list.RemoveAt(0), Throws.InstanceOf<NotSupportedException>());
            Assert.That(() => list.Clear(), Throws.InstanceOf<NotSupportedException>());
            Assert.That(() => list[0] = 2, Throws.InstanceOf<NotSupportedException>());
            Assert.That(list.Count, Is.EqualTo(1));
        }

        [Test]
        public void NonGenericList_TypedMembers_StayWritable()
        {
            // Arrange
            var list = new ObservableListWrapper<int>();

            // Act
            list.Add(1);

            // Assert
            Assert.That(list.IsReadOnly, Is.False);
            Assert.That(list, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void NonGenericCopyTo_ObjectArray_ItemsAreCopiedAtIndex()
        {
            // Arrange
            ICollection list = new ObservableListWrapper<int>() { 1, 2 };
            var array = new object[3];

            // Act
            list.CopyTo(array, 1);

            // Assert
            Assert.That(array, Is.EqualTo(new object[] { null, 1, 2 }));
        }

        [Test]
        public void NonGenericCopyTo_TooSmallArray_Throws()
        {
            // Arrange
            ICollection list = new ObservableListWrapper<int>() { 1, 2 };

            // Act
            // Assert
            Assert.That(() => list.CopyTo(new object[2], 1), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void RemoveAt_EmptyList_Throws()
        {
            // Arrange
            var list = new ObservableListWrapper<int>();

            // Act
            // Assert
            Assert.That(() => list.RemoveAt(0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}
