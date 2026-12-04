using System;
using System.Collections.Generic;
using System.ComponentModel;
using RedSharp.Mvvm.Collections.Abstracts;
using RedSharp.Mvvm.Collections.Wrappers;

namespace RedSharp.Mvvm.Collections.Tests.Wrappers
{
    /// <summary>
    /// A collection must not be modified from a handler of its own notification,
    /// otherwise the subscribers receive the events out of order.
    /// </summary>
    /// <remarks>
    /// The handlers are invoked in try {..} catch {..}, so the exception is caught inside the handler to be checked.
    /// </remarks>
    public class ReentrancyTest
    {
        private class TestItem : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;

            public void Change() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Name"));
        }

        private static Exception Catch(Action action)
        {
            try
            {
                action.Invoke();

                return null;
            }
            catch (Exception exception)
            {
                return exception;
            }
        }

        //=======================================================================================================//

        [Test]
        public void List_ModifiedFromCollectionChanged_Throws()
        {
            // Arrange
            var list = new ObservableListWrapper<int>();
            var exception = default(Exception);

            list.CollectionChanged += (sender, arguments) => exception = Catch(() => list.Add(2));

            // Act
            list.Add(1);

            // Assert
            Assert.That(exception, Is.InstanceOf<InvalidOperationException>());
            Assert.That(list, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void List_ModifiedFromCountChanging_Throws()
        {
            // Arrange
            var list = new ObservableListWrapper<int>() { 1, 2, 3 };
            var exception = default(Exception);

            list.PropertyChanging += (sender, arguments) => exception = Catch(() => list.Clear());

            // Act
            list.RemoveAt(2);

            // Assert
            Assert.That(exception, Is.InstanceOf<InvalidOperationException>());
            Assert.That(list, Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void List_ModifiedFromCountChanged_Throws()
        {
            // Arrange
            var list = new ObservableListWrapper<int>();
            var exception = default(Exception);

            list.PropertyChanged += (sender, arguments) => exception = Catch(() => list.Insert(0, 2));

            // Act
            list.Add(1);

            // Assert
            Assert.That(exception, Is.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void List_ModifiedAfterNotifications_DoesNotThrow()
        {
            // Arrange
            var list = new ObservableListWrapper<int>();

            list.CollectionChanged += (sender, arguments) => throw new InvalidOperationException();
            list.PropertyChanged += (sender, arguments) => throw new InvalidOperationException();
            list.Add(1);

            // Act
            // Assert
            Assert.DoesNotThrow(() => list.Add(2));
        }

        [Test]
        public void List_ModifiedFromItemChanged_DoesNotThrow()
        {
            // Arrange
            var item = new TestItem();
            var list = new ObservableListWrapper<TestItem>() { item };
            var exception = default(Exception);

            list.ItemChanged += (sender, arguments) => exception = Catch(() => list.Remove(item));

            // Act
            item.Change();

            // Assert
            Assert.That(exception, Is.Null);
            Assert.That(list, Is.Empty);
        }

        //=======================================================================================================//

        [Test]
        public void Collection_ModifiedFromCollectionChanged_Throws()
        {
            // Arrange
            var collection = new ObservableCollectionWrapper<int>(new List<int>());
            var exception = default(Exception);

            collection.CollectionChanged += (sender, arguments) => exception = Catch(() => collection.Add(2));

            // Act
            collection.Add(1);

            // Assert
            Assert.That(exception, Is.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void Set_ModifiedFromCollectionChanged_Throws()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>();
            var exception = default(Exception);

            set.CollectionChanged += (sender, arguments) => exception = Catch(() => set.Add(2));

            // Act
            set.Add(1);

            // Assert
            Assert.That(exception, Is.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void Dictionary_ModifiedFromCollectionChanged_Throws()
        {
            // Arrange
            var dictionary = new ObservableDictionaryWrapper<int, string>();
            var exception = default(Exception);

            dictionary.CollectionChanged += (sender, arguments) => exception = Catch(() => dictionary[2] = "2");

            // Act
            dictionary.Add(1, "1");

            // Assert
            Assert.That(exception, Is.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void Dictionary_ModifiedFromKeysCollectionChanged_Throws()
        {
            // Arrange
            var dictionary = new ObservableDictionaryWrapper<int, string>();
            var exception = default(Exception);

            dictionary.Keys.CollectionChanged += (sender, arguments) => exception = Catch(() => dictionary.Remove(1));

            // Act
            dictionary.Add(1, "1");

            // Assert
            Assert.That(exception, Is.InstanceOf<InvalidOperationException>());
            Assert.That(dictionary.ContainsKey(1), Is.True);
        }
    }
}
