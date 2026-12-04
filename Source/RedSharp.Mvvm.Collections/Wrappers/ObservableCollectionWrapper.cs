using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Collections.Abstracts;
using RedSharp.Mvvm.Collections.Helpers;
using RedSharp.Mvvm.Collections.Interfaces;
using RedSharp.Mvvm.Collections.Properties;
using RedSharp.Mvvm.Collections.Utils;

namespace RedSharp.Mvvm.Collections.Wrappers
{
    /// <summary>
    /// A simple wrapper that implements <see cref="IObservableCollection{TItem}"/>.
    /// </summary>
    /// <remarks>
    /// I have to warn you that this is a wrapper object with an additional functionality,
    /// so it may require more actions to do the same things.
    /// <br/>
    /// <br/>The items are duplicated in an internal list in the insertion order, the order of the wrapped collection is ignored
    /// (f.e. the order of <see cref="HashSet{T}"/> changes unpredictably after removals, the sorting of <see cref="SortedSet{T}"/> is not applied).
    /// The list provides indexes for the notifications (WPF and Avalonia need them) and the read-only non-generic <see cref="IList"/>.
    /// <br/>Costs: one more reference per item, <see cref="Remove(TItem)"/> is O(n). <see cref="Contains(TItem)"/> stays as fast as in the wrapped collection.
    /// <br/>The wrapped collection must not be modified directly, the changes are not visible to the wrapper.
    /// <br/>
    /// <br/>The non-generic <see cref="IList"/> is implemented explicitly and read-only, only for UI frameworks:
    /// Avalonia rejects an <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> source without it,
    /// WPF uses a faster view without a snapshot copy of the items.
    /// </remarks>
    public class ObservableCollectionWrapper<TItem> : NotifyCollectionChangedBase<TItem>, IObservableCollection<TItem>, IList
    {
        private readonly ICollection<TItem> _internalCollection;

        /// <summary>
        /// The same items in the insertion order.
        /// </summary>
        private readonly List<TItem> _items;

        /// <summary>
        /// The equality of the wrapped collection, to find in <see cref="_items"/> the item it has removed.
        /// </summary>
        private readonly IEqualityComparer<TItem> _comparer;

        /// <param name="internalCollection">The wrapped collection.</param>
        /// <param name="comparer">
        /// The equality the wrapped collection uses, it is necessary to find the item the collection has removed.
        /// If null, it is taken from <see cref="HashSet{T}"/> and <see cref="SortedSet{T}"/>,
        /// otherwise <see cref="EqualityComparer{T}.Default"/> is used.
        /// <br/>A wrong equality does not break the wrapper, but every such removal raises a reset instead of a removal.
        /// </param>
        public ObservableCollectionWrapper(ICollection<TItem> internalCollection, IEqualityComparer<TItem> comparer = null)
        {
            ArgumentsGuard.ThrowIfNull(internalCollection, nameof(internalCollection));

            _internalCollection = internalCollection;
            _items = new List<TItem>(internalCollection);
            _comparer = comparer ?? GetComparer(internalCollection);

            TrackChanges(_items);
        }

        /// <inheritdoc/>
        public bool IsReadOnly => _internalCollection.IsReadOnly;

        /// <inheritdoc/>
        /// <remarks>
        /// Can be observed.
        /// </remarks>
        public int Count => _items.Count;

        /// <inheritdoc/>
        /// <remarks>
        /// Only the items actually added are notified, see <see cref="Add(TItem)"/>.
        /// </remarks>
        public void AddRange(IEnumerable<TItem> items)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            // a lazy sequence has to be enumerated only once (otherwise f.e. "Select(model => new ViewModel(model))"
            // creates new instances on every enumeration), and the collection itself can be passed as the items
            var candidates = items.ToArray();

            if (candidates.Length == 0)
                return;

            var index = _items.Count;
            var addedItems = new List<TItem>(candidates.Length);

            RaiseCountChanging();

            foreach (var candidate in candidates)
            {
                var count = _internalCollection.Count;

                _internalCollection.Add(candidate);

                if (_internalCollection.Count == count)
                    continue;

                _items.Add(candidate);
                addedItems.Add(candidate);
            }

            RaiseCountChanged();

            if (addedItems.Count == 0)
                return;

            TrackChanges(addedItems);
            RaiseAdding(addedItems, index);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// A collection with unique items (f.e. <see cref="HashSet{T}"/> as <see cref="ICollection{T}"/>) ignores a duplicate silently,
        /// so the item is notified and tracked only if the count has changed.
        /// <br/>The count notifications are raised anyway: whether the item is added is known only after the adding.
        /// </remarks>
        public void Add(TItem item)
        {
            ThrowIfCannotModify();

            var count = _internalCollection.Count;

            RaiseCountChanging();

            _internalCollection.Add(item);

            if (_internalCollection.Count == count)
            {
                RaiseCountChanged();

                return;
            }

            var index = _items.Count;

            _items.Add(item);

            RaiseCountChanged();
            TrackChanges(item);
            RaiseAdding(item, index);
        }

        /// <inheritdoc/>
        public bool Contains(TItem item)
        {
            return _internalCollection.Contains(item);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The removed items are scattered over the collection, so a notification is always raised per item with its index,
        /// regardless of <see cref="SupportOptions.RangeNotificationMode"/>.
        /// </remarks>
        public void RemoveRange(IEnumerable<TItem> items)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            if (_items.Count == 0)
                return;

            // copied, because the collection itself can be passed as the items
            var candidates = items.ToArray();

            var removedItems = new List<TItem>();
            var removedIndexes = new List<int>();
            var isSynchronized = true;
            var isChanging = false;

            foreach (var candidate in candidates)
            {
                // checked before, so the count notifications are raised only if something is really removed
                if (!_internalCollection.Contains(candidate))
                    continue;

                if (!isChanging)
                {
                    RaiseCountChanging();

                    isChanging = true;
                }

                var index = IndexOfStored(candidate);

                _internalCollection.Remove(candidate);

                if (index == -1)
                {
                    isSynchronized = false;

                    continue;
                }

                // the stored instance, not the candidate: they can be only equal, but tracked is the stored one
                removedItems.Add(_items[index]);
                removedIndexes.Add(index);

                _items.RemoveAt(index);
            }

            if (!isSynchronized)
            {
                UntrackChanges(removedItems);
                Resynchronize();
                RaiseCountChanged();
                RaiseReset();

                return;
            }

            if (!isChanging)
                return;

            RaiseCountChanged();
            UntrackChanges(removedItems);
            RaiseRemovedItems(removedItems, removedIndexes);
        }

        /// <inheritdoc/>
        public bool Remove(TItem item)
        {
            ThrowIfCannotModify();

            if (!_internalCollection.Contains(item))
                return false;

            var index = IndexOfStored(item);

            RaiseCountChanging();

            _internalCollection.Remove(item);

            if (index == -1)
            {
                Resynchronize();
                RaiseCountChanged();
                RaiseReset();

                return true;
            }

            // the stored instance, not the argument: they can be only equal, but tracked is the stored one
            var storedItem = _items[index];

            _items.RemoveAt(index);

            RaiseCountChanged();
            UntrackChanges(storedItem);
            RaiseRemoving(storedItem, index);

            return true;
        }

        /// <inheritdoc/>
        public void Clear()
        {
            ThrowIfCannotModify();

            if (_items.Count == 0)
                return;

            UntrackChanges(_items);

            RaiseCountChanging();

            _internalCollection.Clear();
            _items.Clear();

            RaiseCountChanged();
            RaiseReset();
        }

        /// <inheritdoc/>
        public IEnumerator<TItem> GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        /// <inheritdoc/>
        public void CopyTo(TItem[] array, int arrayIndex)
        {
            _items.CopyTo(array, arrayIndex);
        }

        //====================================================================================================//
        //==================================== Non-generic IList (read-only) =================================//

        /// <inheritdoc/>
        object IList.this[int index]
        {
            get => _items[index];
            set => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);
        }

        /// <inheritdoc/>
        bool IList.IsReadOnly => true;

        /// <inheritdoc/>
        bool IList.IsFixedSize => true;

        /// <inheritdoc/>
        bool ICollection.IsSynchronized => false;

        /// <inheritdoc/>
        object ICollection.SyncRoot => this;

        /// <inheritdoc/>
        bool IList.Contains(object value) => NonGenericListHelper.IsCompatibleObject<TItem>(value) && _internalCollection.Contains((TItem)value);

        /// <inheritdoc/>
        int IList.IndexOf(object value) => NonGenericListHelper.IsCompatibleObject<TItem>(value) ? IndexOfStored((TItem)value) : -1;

        /// <inheritdoc/>
        void ICollection.CopyTo(Array array, int index) => NonGenericListHelper.CopyTo(_items, array, index);

        /// <inheritdoc/>
        int IList.Add(object value) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

        /// <inheritdoc/>
        void IList.Insert(int index, object value) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

        /// <inheritdoc/>
        void IList.Remove(object value) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

        /// <inheritdoc/>
        void IList.RemoveAt(int index) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

        /// <inheritdoc/>
        void IList.Clear() => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

        //====================================================================================================//

        private static IEqualityComparer<TItem> GetComparer(ICollection<TItem> collection)
        {
            switch (collection)
            {
                case HashSet<TItem> set:
                    return set.Comparer;
                case SortedSet<TItem> set:
                    return new ComparerEqualityAdapter<TItem>(set.Comparer);
                default:
                    return EqualityComparer<TItem>.Default;
            }
        }

        /// <summary>
        /// The index of the first stored item equal by the equality of the wrapped collection.
        /// </summary>
        private int IndexOfStored(TItem item)
        {
            for (var i = 0; i < _items.Count; i++)
                if (_comparer.Equals(_items[i], item))
                    return i;

            return -1;
        }

        /// <summary>
        /// Synchronizes the list with the wrapped collection: removes and untracks the items the collection does not contain anymore,
        /// appends and tracks the new ones. Also the fallback for a wrapped collection with an unknown equality
        /// (f.e. a custom set with its own comparer), when a removed item cannot be found in the list.
        /// </summary>
        /// <remarks>
        /// Raises nothing: the caller has to raise <see cref="RaiseCountChanging"/> before it,
        /// <see cref="RaiseCountChanged"/> and a reset after it.
        /// <br/>The kept items stay in their order, the new ones are appended in the order of the wrapped collection.
        /// <br/>The lookup uses the equality of the wrapped collection, except <see cref="ComparerEqualityAdapter{TItem}"/> (it has no hash code),
        /// in that case the default equality is used: the list stores the same instances as the collection.
        /// If the list still does not match the collection (f.e. the equality is unknown or the collection has duplicates),
        /// it is rebuilt completely in the order of the collection.
        /// </remarks>
        private void Resynchronize()
        {
            var comparer = _comparer;

            if (_comparer is ComparerEqualityAdapter<TItem>)
                comparer = null;

            var temp = new HashSet<TItem>(_internalCollection, comparer);

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var item = _items[i];

                if (temp.Remove(item))
                    continue;

                _items.RemoveAt(i);

                UntrackChanges(item);
            }

            // the new ones to the end
            foreach (var item in temp)
            {
                _items.Add(item);

                TrackChanges(item);
            }

            // f.e. the equality is unknown and the same item is kept and added again
            if (_items.Count != _internalCollection.Count)
            {
                UntrackChanges(_items);

                _items.Clear();
                _items.AddRange(_internalCollection);

                TrackChanges(_items);
            }
        }

        /// <summary>
        /// The count and the indexer change together, as in <see cref="System.Collections.ObjectModel.ObservableCollection{T}"/>,
        /// "Item[]" is necessary for the bindings to the indexer (f.e. "Items[0]").
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RaiseCountChanging()
        {
            RaisePropertyChanging(CountChangingArgs);
            RaisePropertyChanging(IndexerChanging);
        }

        /// <inheritdoc cref="RaiseCountChanging"/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RaiseCountChanged()
        {
            RaisePropertyChanged(CountChangedArgs);
            RaisePropertyChanged(IndexerChanged);
        }

        /// <summary>
        /// The removed items are scattered over the collection, so a notification is always raised per item,
        /// every index is valid for the state after the previous removals.
        /// </summary>
        private void RaiseRemovedItems(List<TItem> removedItems, List<int> removedIndexes)
        {
            for (var i = 0; i < removedItems.Count; i++)
                RaiseRemoving(removedItems[i], removedIndexes[i]);
        }

        /// <summary>
        /// Has to be invoked at the beginning of every modifying method.
        /// </summary>
        /// <exception cref="NotSupportedException">The wrapped collection is read-only.</exception>
        /// <exception cref="InvalidOperationException">The collection is raising its notifications.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void ThrowIfCannotModify()
        {
            if (IsReadOnly)
                throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            CheckReentrancy();
        }

        /// <summary>
        /// Synchronizes the items with the wrapped collection after it was modified directly by a derived class
        /// (f.e. by a bulk operation of the collection itself), raises the count notifications and a reset.
        /// </summary>
        /// <remarks>
        /// The count and the enumeration are provided by the list, so the subscribers of the "changing" notifications
        /// still see the old state, even though the wrapped collection is already modified.
        /// <br/>The kept items stay in their order, the new ones are appended in the order of the wrapped collection.
        /// <br/>The caller has to check <see cref="ThrowIfCannotModify"/> before modifying the wrapped collection.
        /// </remarks>
        protected void SynchronizeWithCollection()
        {
            RaiseCountChanging();
            Resynchronize();
            RaiseCountChanged();
            RaiseReset();
        }
    }
}
