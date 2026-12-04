using System.Collections.Generic;

namespace RedSharp.Mvvm.Collections.Interfaces
{
    /// <summary>
    /// Implementation of <see cref="IReadOnlyDictionary{TKey, TValue}"/> with reactivity
    /// </summary>
    /// <remarks>
    /// The property <see cref="IReadOnlyCollection{T}.Count"/> can be observed.
    /// <br/>
    /// <br/><see cref="Keys"/> and <see cref="Values"/> are redeclared with "new" to return observable collections,
    /// they must return the same instances as <see cref="IReadOnlyDictionary{TKey, TValue}.Keys"/>
    /// and <see cref="IReadOnlyDictionary{TKey, TValue}.Values"/>.
    /// </remarks>
    public interface IReadOnlyObservableDictionary<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>, IReadOnlyObservableCollection<KeyValuePair<TKey, TValue>>
    {
        /// <summary>
        /// A read-only collection of the dictionary keys with reactivity.
        /// </summary>
        new IReadOnlyObservableCollection<TKey> Keys { get; }

        /// <summary>
        /// A read-only collection of the dictionary values with reactivity.
        /// </summary>
        new IReadOnlyObservableCollection<TValue> Values { get; }
    }
}
