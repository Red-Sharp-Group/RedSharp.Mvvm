using System;
using System.Collections.Generic;

namespace RedSharp.Mvvm.Collections.Interfaces
{
    /// <summary>
    /// Implementation of <see cref="IList{T}"/> with reactivity
    /// </summary>
    /// <remarks>
    /// The property <see cref="IObservableCollection{T}.Count"/> can be observed.
    /// <br/>
    /// <br/>Members redeclared with "new" are the same members as their counterparts in the base interfaces,
    /// they exist only to avoid the compiler ambiguity. An implementation must return the same result
    /// whichever interface the object is accessed through (the simplest way is a single public member).
    /// </remarks>
    public interface IObservableList<TItem> : IList<TItem>, IReadOnlyObservableList<TItem>, IObservableCollection<TItem>
    {
        /// <summary>
        /// Gets or sets the item at the specified index.
        /// </summary>
        /// <remarks>
        /// Redeclared to avoid ambiguity between <see cref="IList{T}"/> and <see cref="IReadOnlyList{T}"/> indexers.
        /// </remarks>
        new TItem this[int index] { get; set; }

        /// <summary>
        /// Inserts a group of items at the specified index as a single operation
        /// </summary>
        /// <remarks>
        /// Preferable for performance to inserting items one by one
        /// </remarks>
        /// <exception cref="NotSupportedException">The collection is read-only</exception>
        void InsertRange(int index, IEnumerable<TItem> items);

        /// <summary>
        /// Removes a range of items starting at the specified index as a single operation
        /// </summary>
        /// <remarks>
        /// Preferable for performance to removing items one by one
        /// </remarks>
        /// <exception cref="NotSupportedException">The collection is read-only</exception>
        void RemoveRange(int index, int count);
    }
}
