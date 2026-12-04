using System.Collections.Generic;
using RedSharp.Mvvm.Collections.Interfaces;
using RedSharp.Mvvm.Collections.Wrappers;

namespace RedSharp.Mvvm.Collections.Tests.Interfaces
{
    /// <summary>
    /// Guards the members that exist in both "mutable" and "read-only" branches of the BCL interfaces
    /// (<see cref="ICollection{T}"/> / <see cref="IReadOnlyCollection{T}"/>, <see cref="IList{T}"/> / <see cref="IReadOnlyList{T}"/>,
    /// <see cref="IDictionary{TKey, TValue}"/> / <see cref="IReadOnlyDictionary{TKey, TValue}"/>).
    /// </summary>
    /// <remarks>
    /// Our interfaces inherit both branches at once. Without redeclaring such members with "new",
    /// a call like <c>observableList.Count</c> does not compile (CS0229 / CS0121 ambiguity),
    /// even though the implementing class has a single public <c>Count</c>.
    /// <br/>
    /// <br/>The test works in two ways:
    /// <br/>1. <see cref="UseMembersThroughInterfaces"/> is never called, it only has to compile.
    /// If the ambiguity comes back, the test project fails to build.
    /// <br/>2. The [Test] methods check the implicit contract of the redeclared members:
    /// the result must be the same through whichever interface the object is accessed.
    /// <br/>
    /// <br/>See also <see cref="InterfaceAmbiguityTest"/>, it finds the same problem in any interface of the assembly automatically.
    /// </remarks>
    public class InterfaceMembersUsageTest
    {
        /// <summary>
        /// Compile-time check, do not remove even though it is "unused".
        /// </summary>
        private static int UseMembersThroughInterfaces(
            IObservableCollection<int> collection,
            IObservableList<int> list,
            IObservableSet<int> set,
            IObservableDictionary<int, int> dictionary,
            IReadOnlyObservableList<int> readOnlyList,
            IReadOnlyObservableDictionary<int, int> readOnlyDictionary)
        {
            list[0] = list[0];
            dictionary[0] = dictionary[0];

            var result = collection.Count + list.Count + set.Count + dictionary.Count
                       + readOnlyList.Count + readOnlyList[0]
                       + dictionary.Keys.Count + dictionary.Values.Count
                       + readOnlyDictionary.Count + readOnlyDictionary[0]
                       + readOnlyDictionary.Keys.Count + readOnlyDictionary.Values.Count;

            if (dictionary.ContainsKey(0) && dictionary.TryGetValue(0, out var value))
                result += value;

            if (readOnlyDictionary.ContainsKey(0) && readOnlyDictionary.TryGetValue(0, out value))
                result += value;

            return result;
        }

        //=======================================================================================================//

        [Test]
        public void Count_ListThroughAllInterfaces_ReturnsSameValue()
        {
            // Arrange
            var list = new ObservableListWrapper<int>(new List<int> { 1, 2, 3 });

            // Act
            // Assert
            Assert.That(((IObservableList<int>)list).Count, Is.EqualTo(3));
            Assert.That(((IObservableCollection<int>)list).Count, Is.EqualTo(3));
            Assert.That(((ICollection<int>)list).Count, Is.EqualTo(3));
            Assert.That(((IReadOnlyCollection<int>)list).Count, Is.EqualTo(3));
        }

        [Test]
        public void Indexer_ListThroughAllInterfaces_ReturnsSameValue()
        {
            // Arrange
            var list = new ObservableListWrapper<int>(new List<int> { 1, 2, 3 });

            // Act
            ((IObservableList<int>)list)[1] = 20;

            // Assert
            Assert.That(((IObservableList<int>)list)[1], Is.EqualTo(20));
            Assert.That(((IList<int>)list)[1], Is.EqualTo(20));
            Assert.That(((IReadOnlyList<int>)list)[1], Is.EqualTo(20));
        }

        [Test]
        public void Count_SetThroughAllInterfaces_ReturnsSameValue()
        {
            // Arrange
            var set = new ObservableSetWrapper<int>(new HashSet<int> { 1, 2, 3 });

            // Act
            // Assert
            Assert.That(((IObservableSet<int>)set).Count, Is.EqualTo(3));
            Assert.That(((ICollection<int>)set).Count, Is.EqualTo(3));
            Assert.That(((IReadOnlyCollection<int>)set).Count, Is.EqualTo(3));
        }

        [Test]
        public void Members_DictionaryThroughAllInterfaces_ReturnSameValues()
        {
            // Arrange
            var dictionary = new ObservableDictionaryWrapper<int, string>(new Dictionary<int, string> { [1] = "one", [2] = "two" });

            var observable = (IObservableDictionary<int, string>)dictionary;
            var readOnlyObservable = (IReadOnlyObservableDictionary<int, string>)dictionary;
            var mutable = (IDictionary<int, string>)dictionary;
            var readOnly = (IReadOnlyDictionary<int, string>)dictionary;

            // Act
            observable[3] = "three";

            // Assert
            Assert.That(observable.Count, Is.EqualTo(3));
            Assert.That(readOnlyObservable.Count, Is.EqualTo(3));
            Assert.That(mutable.Count, Is.EqualTo(3));
            Assert.That(readOnly.Count, Is.EqualTo(3));

            Assert.That(observable[3], Is.EqualTo("three"));
            Assert.That(readOnlyObservable[3], Is.EqualTo("three"));
            Assert.That(mutable[3], Is.EqualTo("three"));
            Assert.That(readOnly[3], Is.EqualTo("three"));

            Assert.That(observable.ContainsKey(3), Is.True);
            Assert.That(readOnlyObservable.ContainsKey(3), Is.True);
            Assert.That(mutable.ContainsKey(3), Is.True);
            Assert.That(readOnly.ContainsKey(3), Is.True);

            Assert.That(observable.TryGetValue(2, out var first) && first == "two", Is.True);
            Assert.That(readOnly.TryGetValue(2, out var second) && second == "two", Is.True);
        }

        [Test]
        public void KeysAndValues_DictionaryThroughAllInterfaces_ReturnSameInstances()
        {
            // Arrange
            var dictionary = new ObservableDictionaryWrapper<int, string>(new Dictionary<int, string> { [1] = "one" });

            // Act
            var keys = ((IObservableDictionary<int, string>)dictionary).Keys;
            var values = ((IObservableDictionary<int, string>)dictionary).Values;

            // Assert
            Assert.That(((IReadOnlyObservableDictionary<int, string>)dictionary).Keys, Is.SameAs(keys));
            Assert.That(((IDictionary<int, string>)dictionary).Keys, Is.SameAs(keys));
            Assert.That(((IReadOnlyDictionary<int, string>)dictionary).Keys, Is.SameAs(keys));

            Assert.That(((IReadOnlyObservableDictionary<int, string>)dictionary).Values, Is.SameAs(values));
            Assert.That(((IDictionary<int, string>)dictionary).Values, Is.SameAs(values));
            Assert.That(((IReadOnlyDictionary<int, string>)dictionary).Values, Is.SameAs(values));
        }
    }
}
