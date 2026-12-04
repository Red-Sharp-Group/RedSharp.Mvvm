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
    public class ObservableDictionaryWrapperTest
    {
        /// <summary>
        /// Equal by the name, so an equal value can be another instance.
        /// </summary>
        private class TestItem : INotifyPropertyChanged
        {
            public TestItem(string name) => Name = name;

            public event PropertyChangedEventHandler PropertyChanged;

            public string Name { get; }

            public void Change() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));

            public override bool Equals(object obj) => obj is TestItem item && item.Name == Name;

            public override int GetHashCode() => Name.GetHashCode();
        }

        /// <summary>
        /// The dictionary, its keys and its values replayed by the events.
        /// </summary>
        private class Replayers
        {
            private readonly ObservableDictionaryWrapper<string, TestItem> _dictionary;

            public Replayers(ObservableDictionaryWrapper<string, TestItem> dictionary)
            {
                _dictionary = dictionary;

                Pairs = new NotificationReplayer(dictionary);
                Keys = new NotificationReplayer(dictionary.Keys);
                Values = new NotificationReplayer(dictionary.Values);
            }

            public NotificationReplayer Pairs { get; }

            public NotificationReplayer Keys { get; }

            public NotificationReplayer Values { get; }

            public void AssertEqual()
            {
                Assert.That(Pairs.Items, Is.EqualTo(_dictionary.Cast<object>()));
                Assert.That(Keys.Items, Is.EqualTo(_dictionary.Keys.Cast<object>()));
                Assert.That(Values.Items, Is.EqualTo(_dictionary.Values.Cast<object>()));
            }
        }

        private static ObservableDictionaryWrapper<string, TestItem> Create(params string[] keys)
        {
            var dictionary = new ObservableDictionaryWrapper<string, TestItem>(new Dictionary<string, TestItem>(StringComparer.OrdinalIgnoreCase));

            foreach (var key in keys)
                dictionary.Add(key, new TestItem(key));

            return dictionary;
        }

        //=======================================================================================================//

        [TestCase(RangeNotificationMode.Package)]
        [TestCase(RangeNotificationMode.Single)]
        [TestCase(RangeNotificationMode.Reset)]
        public void Operations_AnyMode_ReplayedCopiesAreEqual(RangeNotificationMode mode)
        {
            // Arrange
            var originalMode = SupportOptions.RangeNotificationMode;
            var dictionary = Create("a", "b", "c");
            var replayers = new Replayers(dictionary);

            SupportOptions.RangeNotificationMode = mode;

            try
            {
                // Act
                dictionary.Add("d", new TestItem("d"));
                dictionary.Remove("b");
                dictionary["c"] = new TestItem("c2");
                dictionary["e"] = new TestItem("e");
                dictionary.AddRange(new[] { Pair("f"), Pair("a"), Pair("g") });
                dictionary.RemoveRange(new[] { Pair("g"), Pair("a"), Pair("x") });
                dictionary.Remove(Pair("d"));
            }
            finally
            {
                SupportOptions.RangeNotificationMode = originalMode;
            }

            // Assert
            Assert.That(dictionary.Keys, Is.EqualTo(new[] { "c", "e", "f" }));
            replayers.AssertEqual();
        }

        [Test]
        public void Order_AfterRemovals_InsertionOrderInAllCollections()
        {
            // Arrange
            var dictionary = Create("a", "b", "c");

            // Act
            // a Dictionary puts "d" into the slot of "a"
            dictionary.Remove("a");
            dictionary.Add("d", new TestItem("d"));

            // Assert
            Assert.That(dictionary.Keys, Is.EqualTo(new[] { "b", "c", "d" }));
            Assert.That(dictionary.Values.Select(item => item.Name), Is.EqualTo(new[] { "b", "c", "d" }));
            Assert.That(dictionary.Select(pair => pair.Key), Is.EqualTo(new[] { "b", "c", "d" }));
        }

        [Test]
        public void IList_DictionaryKeysValues_ReadOnlyWithSameIndexes()
        {
            // Arrange
            var dictionary = Create("a", "b");
            var pairs = (IList)dictionary;
            var keys = (IList)dictionary.Keys;
            var values = (IList)dictionary.Values;

            // Act
            // Assert
            Assert.That(pairs.IsReadOnly && keys.IsReadOnly && values.IsReadOnly, Is.True);
            Assert.That(((KeyValuePair<string, TestItem>)pairs[1]).Key, Is.EqualTo("b"));
            Assert.That(keys[1], Is.EqualTo("b"));
            Assert.That(values[1], Is.SameAs(dictionary["b"]));
            Assert.That(keys.IndexOf("b"), Is.EqualTo(1));
            // the same equality as Contains: the dictionary ignores the case
            Assert.That(keys.Contains("B"), Is.True);
            Assert.That(keys.IndexOf("B"), Is.EqualTo(1));
            Assert.That(values.IndexOf(new TestItem("b")), Is.EqualTo(1));
            Assert.That(pairs.IndexOf(new KeyValuePair<string, TestItem>("B", new TestItem("b"))), Is.EqualTo(1));
            Assert.Throws<NotSupportedException>(() => keys.Add("c"));
        }

        //=======================================================================================================//

        [Test]
        public void RemoveRange_LazySequenceOverItself_Removed()
        {
            // Arrange
            var dictionary = Create("a", "b", "c");
            var replayers = new Replayers(dictionary);

            // Act
            dictionary.RemoveRange(dictionary.Where(pair => pair.Key != "b"));

            // Assert
            Assert.That(dictionary.Keys, Is.EqualTo(new[] { "b" }));
            replayers.AssertEqual();
        }

        [Test]
        public void RemoveRange_NothingMatches_NoNotifications()
        {
            // Arrange
            var dictionary = Create("a");
            var replayers = new Replayers(dictionary);
            var changing = 0;

            dictionary.PropertyChanging += (sender, arguments) => changing++;

            // Act
            // the key exists, but the value is not equal
            dictionary.RemoveRange(new[] { new KeyValuePair<string, TestItem>("a", new TestItem("other")), Pair("x") });

            // Assert
            Assert.That(replayers.Pairs.Events, Is.Empty);
            Assert.That(changing, Is.Zero);
        }

        [Test]
        public void Remove_EqualKeyAndValue_StoredInstancesRaisedAndUntracked()
        {
            // Arrange
            var stored = new TestItem("a");
            var dictionary = Create();
            var removedKeys = new List<object>();
            var removedValues = new List<object>();
            var changed = 0;

            dictionary.Add("A", stored);
            dictionary.Keys.CollectionChanged += (sender, arguments) => removedKeys.AddRange(arguments.OldItems.Cast<object>());
            dictionary.Values.CollectionChanged += (sender, arguments) => removedValues.AddRange(arguments.OldItems.Cast<object>());
            dictionary.ItemChanged += (sender, arguments) => changed++;

            // Act
            dictionary.Remove(new KeyValuePair<string, TestItem>("a", new TestItem("a")));
            stored.Change();

            // Assert
            Assert.That(removedKeys, Is.EqualTo(new[] { "A" }));
            Assert.That(removedValues.Single(), Is.SameAs(stored));
            Assert.That(changed, Is.Zero);
        }

        [Test]
        public void Add_ExistingKey_ThrowsWithoutNotifications()
        {
            // Arrange
            var dictionary = Create("a");
            var replayers = new Replayers(dictionary);
            var changing = 0;

            dictionary.PropertyChanging += (sender, arguments) => changing++;

            // Act
            // Assert
            Assert.Throws<ArgumentException>(() => dictionary.Add("A", new TestItem("a")));
            Assert.That(replayers.Pairs.Events, Is.Empty);
            Assert.That(changing, Is.Zero);
        }

        [Test]
        public void AddAndRemove_Indexer_Raised()
        {
            // Arrange
            var dictionary = Create();
            var properties = new List<string>();

            dictionary.PropertyChanged += (sender, arguments) => properties.Add(arguments.PropertyName);

            // Act
            dictionary.Add("a", new TestItem("a"));
            dictionary.Remove("a");

            // Assert
            Assert.That(properties.Count(name => name == "Item[]"), Is.EqualTo(2));
            Assert.That(properties.Count(name => name == "Count"), Is.EqualTo(2));
        }

        [Test]
        public void Indexer_ExistingKey_ReplacedInPairsAndValues()
        {
            // Arrange
            var dictionary = Create("a", "b");
            var replayers = new Replayers(dictionary);
            var keysRaised = 0;

            dictionary.Keys.CollectionChanged += (sender, arguments) => keysRaised++;

            // Act
            dictionary["B"] = new TestItem("b2");

            // Assert
            Assert.That(replayers.Values.Events.Single().Action, Is.EqualTo(NotifyCollectionChangedAction.Replace));
            Assert.That(replayers.Values.Events.Single().NewStartingIndex, Is.EqualTo(1));
            Assert.That(keysRaised, Is.Zero);
            Assert.That(dictionary.Keys, Is.EqualTo(new[] { "a", "b" }));
            replayers.AssertEqual();
        }

        [Test]
        public void ItemChanged_Values_RaisedByDictionaryUntilReplaced()
        {
            // Arrange
            var oldValue = new TestItem("a");
            var newValue = new TestItem("a2");
            var dictionary = Create();
            var changed = new List<object>();

            dictionary.Add("a", oldValue);
            dictionary.ItemChanged += (sender, arguments) => changed.Add(arguments.Item);

            // Act
            oldValue.Change();
            dictionary["a"] = newValue;
            oldValue.Change();
            newValue.Change();

            // Assert
            Assert.That(changed, Is.EqualTo(new object[] { oldValue, newValue }));
        }

        [Test]
        public void Clear_TrackedValues_Untracked()
        {
            // Arrange
            var value = new TestItem("a");
            var dictionary = Create();
            var replayers = new Replayers(dictionary);
            var changed = 0;

            dictionary.Add("a", value);
            dictionary.ItemChanged += (sender, arguments) => changed++;

            // Act
            dictionary.Clear();
            value.Change();

            // Assert
            Assert.That(changed, Is.Zero);
            replayers.AssertEqual();
        }

        //=======================================================================================================//

        [Test]
        public void SortedDictionary_EqualKeyByComparer_PreciseNotifications()
        {
            // Arrange
            var dictionary = new ObservableDictionaryWrapper<string, TestItem>(new SortedDictionary<string, TestItem>(StringComparer.OrdinalIgnoreCase));

            dictionary.Add("B", new TestItem("b"));
            dictionary.Add("A", new TestItem("a"));

            var replayers = new Replayers(dictionary);

            // Act
            dictionary.Remove("b");
            dictionary["a"] = new TestItem("a2");

            // Assert
            Assert.That(replayers.Pairs.Events.Select(item => item.Action),
                        Is.EqualTo(new[] { NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Replace }));
            replayers.AssertEqual();
        }

        [Test]
        public void WrongKeyComparer_Remove_ResetAndSynchronized()
        {
            // Arrange
            var dictionary = new ObservableDictionaryWrapper<string, TestItem>(
                new Dictionary<string, TestItem>(StringComparer.OrdinalIgnoreCase), StringComparer.Ordinal);

            dictionary.Add("A", new TestItem("a"));
            dictionary.Add("B", new TestItem("b"));

            var replayers = new Replayers(dictionary);

            // Act
            dictionary.Remove("a");
            dictionary.RemoveRange(new[] { new KeyValuePair<string, TestItem>("b", new TestItem("b")) });

            // Assert
            Assert.That(dictionary, Is.Empty);
            Assert.That(replayers.Pairs.Events.All(item => item.Action == NotifyCollectionChangedAction.Reset), Is.True);
            replayers.AssertEqual();
        }

        //=======================================================================================================//

        private static KeyValuePair<string, TestItem> Pair(string key) => new KeyValuePair<string, TestItem>(key, new TestItem(key));
    }
}
