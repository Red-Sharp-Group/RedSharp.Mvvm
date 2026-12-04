using System;
using System.Collections.Generic;

namespace RedSharp.Mvvm.Collections.Utils
{
    /// <summary>
    /// Equality by <see cref="IComparer{T}"/>, for the sorted collections
    /// (f.e. <see cref="SortedSet{T}"/>, <see cref="SortedDictionary{TKey, TValue}"/>).
    /// </summary>
    /// <remarks>
    /// Only <see cref="Equals(TItem, TItem)"/> is supported: a comparer has no hash code,
    /// so the adapter cannot be used for a hash based collection.
    /// </remarks>
    internal sealed class ComparerEqualityAdapter<TItem> : IEqualityComparer<TItem>
    {
        private readonly IComparer<TItem> _comparer;

        public ComparerEqualityAdapter(IComparer<TItem> comparer) => _comparer = comparer;

        public bool Equals(TItem x, TItem y) => _comparer.Compare(x, y) == 0;

        public int GetHashCode(TItem obj) => throw new NotSupportedException();
    }
}
