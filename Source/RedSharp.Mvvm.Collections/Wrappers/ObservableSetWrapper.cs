using System.Collections.Generic;
using System.Linq;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Collections.Interfaces;

namespace RedSharp.Mvvm.Collections.Wrappers
{
    /// <summary>
    /// A simple wrapper that implements <see cref="IObservableSet{TItem}"/>.
    /// </summary>
    /// <remarks>
    /// The items, the indexes and the notifications are handled by <see cref="ObservableCollectionWrapper{TItem}"/>,
    /// see its remarks: the items are exposed in the insertion order, the order of the wrapped set is ignored.
    /// <br/>Also, I have to warn you that this is a wrapper object with an additional functionality,
    /// so it may require more actions to do the same things.
    /// </remarks>
    public class ObservableSetWrapper<TItem> : ObservableCollectionWrapper<TItem>, IObservableSet<TItem>
    {
        private readonly ISet<TItem> _internalSet;

        /// <summary>
        /// Creates an instance of a <see cref="HashSet{T}"/> as an internal collection.
        /// </summary>
        public ObservableSetWrapper() : this(new HashSet<TItem>())
        { }

        /// <inheritdoc cref="ObservableCollectionWrapper{TItem}(ICollection{TItem}, IEqualityComparer{TItem})"/>
        public ObservableSetWrapper(ISet<TItem> internalCollection, IEqualityComparer<TItem> comparer = null) : base(internalCollection, comparer)
        {
            _internalSet = internalCollection;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// <see cref="ICollection{T}.Add(T)"/> is the same operation without the result.
        /// </remarks>
        public new bool Add(TItem item)
        {
            var count = Count;

            base.Add(item);

            return Count != count;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The same as <see cref="ObservableCollectionWrapper{TItem}.AddRange(IEnumerable{TItem})"/>.
        /// </remarks>
        public void UnionWith(IEnumerable<TItem> other)
        {
            AddRange(other);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The same as <see cref="ObservableCollectionWrapper{TItem}.RemoveRange(IEnumerable{TItem})"/>.
        /// </remarks>
        public void ExceptWith(IEnumerable<TItem> other)
        {
            RemoveRange(other);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Calculated by the wrapped set (its comparer and its rules are kept, f.e. "other" is treated as a set)
        /// and notified as a reset: the operation is rare, it is not worth calculating the exact difference.
        /// The kept items stay in their order.
        /// </remarks>
        public void IntersectWith(IEnumerable<TItem> other)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(other, nameof(other));

            var count = _internalSet.Count;

            _internalSet.IntersectWith(other);

            // the intersection can only remove, so the same count means nothing has changed
            if (_internalSet.Count == count)
                return;

            SynchronizeWithCollection();
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Calculated by the wrapped set (its comparer and its rules are kept, f.e. "other" is treated as a set)
        /// and notified as a reset: the operation is rare, it is not worth calculating the exact difference.
        /// The kept items stay in their order, the added ones go to the end.
        /// </remarks>
        public void SymmetricExceptWith(IEnumerable<TItem> other)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(other, nameof(other));

            // a lazy sequence has to be enumerated only once: it is checked for emptiness and passed to the set
            var candidates = other.ToArray();

            // every item of a non-empty "other" is either added or removed, so only an empty one changes nothing
            if (candidates.Length == 0)
                return;

            _internalSet.SymmetricExceptWith(candidates);

            SynchronizeWithCollection();
        }

        /// <inheritdoc/>
        public bool IsProperSubsetOf(IEnumerable<TItem> other) => _internalSet.IsProperSubsetOf(other);

        /// <inheritdoc/>
        public bool IsProperSupersetOf(IEnumerable<TItem> other) => _internalSet.IsProperSupersetOf(other);

        /// <inheritdoc/>
        public bool IsSubsetOf(IEnumerable<TItem> other) => _internalSet.IsSubsetOf(other);

        /// <inheritdoc/>
        public bool IsSupersetOf(IEnumerable<TItem> other) => _internalSet.IsSupersetOf(other);

        /// <inheritdoc/>
        public bool Overlaps(IEnumerable<TItem> other) => _internalSet.Overlaps(other);

        /// <inheritdoc/>
        public bool SetEquals(IEnumerable<TItem> other) => _internalSet.SetEquals(other);
    }
}
