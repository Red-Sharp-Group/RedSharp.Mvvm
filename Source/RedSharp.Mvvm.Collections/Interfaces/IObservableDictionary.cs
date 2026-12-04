using System.Collections.Generic;

namespace RedSharp.Mvvm.Collections.Interfaces
{
    /// <summary>
    /// Implementation of <see cref="IDictionary{TKey, TValue}"/> with reactivity
    /// </summary>
    /// <remarks>
    /// The property <see cref="IObservableCollection{T}.Count"/> can be observed.
    /// <br/>
    /// <br/>Members that exist in both <see cref="IDictionary{TKey, TValue}"/> and <see cref="IReadOnlyDictionary{TKey, TValue}"/>
    /// are redeclared with "new" only to avoid the compiler ambiguity, they are the same members as their counterparts.
    /// An implementation must return the same result whichever interface the object is accessed through,
    /// <see cref="Keys"/> and <see cref="Values"/> must return the same instances.
    /// </remarks>
    public interface IObservableDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyObservableDictionary<TKey, TValue>, IObservableCollection<KeyValuePair<TKey, TValue>>
    {
        /// <summary>
        /// Gets or sets the value associated with the specified key.
        /// </summary>
        new TValue this[TKey key] { get; set; }

        /// <summary>
        /// A read-only collection of the dictionary keys with reactivity.
        /// </summary>
        new IReadOnlyObservableCollection<TKey> Keys { get; }

        /// <summary>
        /// A read-only collection of the dictionary values with reactivity.
        /// </summary>
        new IReadOnlyObservableCollection<TValue> Values { get; }

        /// <summary>
        /// Determines whether the dictionary contains the specified key.
        /// </summary>
        new bool ContainsKey(TKey key);

        /// <summary>
        /// Gets the value associated with the specified key.
        /// </summary>
        /// <returns>True if the dictionary contains the specified key</returns>
        new bool TryGetValue(TKey key, out TValue value);
    }
}
