using System;
using System.Collections.Generic;

namespace RedSharp.Mvvm.Collections.Interfaces
{
    /// <summary>
    /// Implementation of <see cref="ICollection{T}"/> with reactivity
    /// </summary>
    /// <remarks>
    /// The property <see cref="Count"/> can be observed.
    /// <br/>Implements <see cref="IReadOnlyCollection{T}"/> as well.
    /// <br/>
    /// <br/>Members redeclared with "new" are the same members as their counterparts in the base interfaces,
    /// they exist only to avoid the compiler ambiguity. An implementation must return the same result
    /// whichever interface the object is accessed through (the simplest way is a single public member).
    /// </remarks>
    public interface IObservableCollection<TItem> : ICollection<TItem>, IReadOnlyObservableCollection<TItem>
    {
        /// <summary>
        /// Gets the number of items in the collection.
        /// </summary>
        /// <remarks>
        /// Redeclared to avoid ambiguity between <see cref="ICollection{T}.Count"/> and <see cref="IReadOnlyCollection{T}.Count"/>.
        /// </remarks>
        new int Count { get; }

        /// <summary>
        /// Adds a group of items as a single operation
        /// </summary>
        /// <remarks>
        /// Preferable for performance to adding items one by one
        /// </remarks>
        /// <exception cref="NotSupportedException">The collection is read-only</exception>
        void AddRange(IEnumerable<TItem> items);

        /// <summary>
        /// Removes a group of items as a single operation
        /// </summary>
        /// <remarks>
        /// Preferable for performance to removing items one by one
        /// </remarks>
        /// <exception cref="NotSupportedException">The collection is read-only</exception>
        void RemoveRange(IEnumerable<TItem> items);
    }
}
