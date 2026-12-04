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

namespace RedSharp.Mvvm.Collections.Wrappers
{
    /// <summary>
    /// A simple wrapper that implements <see cref="IObservableList{TItem}"/>.
    /// </summary>
    /// <remarks>
    /// I have to warn you that this is a wrapper object with an additional functionality,
    /// so it may require more actions to do the same things.
    /// <br/>
    /// <br/>The non-generic <see cref="IList"/> is implemented explicitly and read-only, only for UI frameworks:
    /// Avalonia rejects an <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> source without it,
    /// WPF uses a faster view without a snapshot copy of the items.
    /// The read-only flags disable editing through the non-generic API (f.e. adding or deleting rows by DataGrid),
    /// the collection has to be modified through the typed members.
    /// </remarks>
    public class ObservableListWrapper<TItem> : NotifyCollectionChangedBase<TItem>, IObservableList<TItem>, IList
    {
        private IList<TItem> _internalCollection;

        /// <summary>
        /// Creates an instance of a <see cref="List{T}"/> as an internal collection.
        /// </summary>
        public ObservableListWrapper() : this(new List<TItem>())
        { }

        /// <summary>
        /// Creates an instance of a <see cref="List{T}"/> as an internal collection with given capacity.
        /// </summary>
        public ObservableListWrapper(int capacity) : this(new List<TItem>(capacity))
        { }

        public ObservableListWrapper(IList<TItem> internalCollection)
        {
            ArgumentsGuard.ThrowIfNull(internalCollection, nameof(internalCollection));

            _internalCollection = internalCollection;

            TrackChanges(_internalCollection);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Can be observed.
        /// </remarks>
        public int Count => _internalCollection.Count;

        /// <inheritdoc/>
        public bool IsReadOnly => _internalCollection.IsReadOnly;

        /// <inheritdoc/>
        public TItem this[int index]
        {
            get => _internalCollection[index];
            set
            {
                ThrowIfCannotModify();

                var oldItem = _internalCollection[index];

                // a reference type can be only equal (f.e. an entity by id) but be another instance, it has to be stored
                if (typeof(TItem).IsValueType ? EqualityComparer<TItem>.Default.Equals(oldItem, value) : ReferenceEquals(oldItem, value))
                    return;

                var key = index.ToString();

                RaiseIndexerChanging(key);

                _internalCollection[index] = value;

                RaiseIndexerChanged(key);
                UntrackChanges(oldItem);
                TrackChanges(value);
                RaiseReplacing(oldItem, value, index);
            }
        }

        /// <inheritdoc/>
        public void AddRange(IEnumerable<TItem> items)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            InsertItems(_internalCollection.Count, items.ToArray());
        }

        /// <inheritdoc/>
        public void Add(TItem item)
        {
            ThrowIfCannotModify();

            var index = _internalCollection.Count;

            RaiseCountChanging();

            _internalCollection.Add(item);

            RaiseCountChanged();
            TrackChanges(item);
            RaiseAdding(item, index);
        }

        /// <inheritdoc/>
        public void InsertRange(int index, IEnumerable<TItem> items)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            NumericGuard.ThrowIfLessZero(index, nameof(index));
            NumericGuard.ThrowIfGreater(index, _internalCollection.Count, nameof(index));

            InsertItems(index, items.ToArray());
        }

        /// <inheritdoc/>
        public bool Contains(TItem item)
        {
            return _internalCollection.Contains(item);
        }

        /// <inheritdoc/>
        public int IndexOf(TItem item)
        {
            return _internalCollection.IndexOf(item);
        }

        /// <inheritdoc/>
        public void Insert(int index, TItem item)
        {
            ThrowIfCannotModify();

            // validated before any notification, otherwise the subscribers get "changing" without "changed"
            NumericGuard.ThrowIfLessZero(index, nameof(index));
            NumericGuard.ThrowIfGreater(index, _internalCollection.Count, nameof(index));

            RaiseCountChanging();

            _internalCollection.Insert(index, item);

            RaiseCountChanged();
            TrackChanges(item);
            RaiseAdding(item, index);
        }

        /// <inheritdoc/>
        public void RemoveRange(int index, int count)
        {
            ThrowIfCannotModify();

            // the same rules as List<T>.RemoveRange
            NumericGuard.ThrowIfLessZero(index, nameof(index));
            NumericGuard.ThrowIfLessZero(count, nameof(count));
            NumericGuard.ThrowIfGreater(index, _internalCollection.Count, nameof(index));
            NumericGuard.ThrowIfGreater(count, _internalCollection.Count - index, nameof(count));

            if (count == 0)
                return;

            if (index == 0 && count == _internalCollection.Count)
            {
                Clear();

                return;
            }

            var items = new TItem[count];

            for (var i = 0; i < count; i++)
                items[i] = _internalCollection[index + i];

            RaiseCountChanging();

            if (_internalCollection is List<TItem> list)
            {
                list.RemoveRange(index, count);
            }
            else
            {
                for (var i = 0; i < count; i++)
                    _internalCollection.RemoveAt(index);
            }

            RaiseCountChanged();
            UntrackChanges(items);
            RaiseRemoving(items, index);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The removed items are scattered over the list, so a notification is always raised per item with its index,
        /// regardless of <see cref="Helpers.SupportOptions.RangeNotificationMode"/>.
        /// </remarks>
        public void RemoveRange(IEnumerable<TItem> items)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            if (_internalCollection.Count == 0)
                return;

            // copied, because the list itself can be passed as the items
            var candidates = items.ToArray();

            var removedItems = new List<TItem>();
            var removedIndexes = new List<int>();

            foreach (var candidate in candidates)
            {
                var index = _internalCollection.IndexOf(candidate);

                if (index == -1)
                    continue;

                if (removedItems.Count == 0)
                    RaiseCountChanging();

                // the stored instance, not the candidate: they can be only equal, but tracked is the stored one
                removedItems.Add(_internalCollection[index]);
                removedIndexes.Add(index);

                _internalCollection.RemoveAt(index);
            }

            if (removedItems.Count == 0)
                return;

            RaiseCountChanged();
            UntrackChanges(removedItems);

            // every index is valid for the state after the previous removals
            for (var i = 0; i < removedItems.Count; i++)
                RaiseRemoving(removedItems[i], removedIndexes[i]);
        }

        /// <inheritdoc/>
        public bool Remove(TItem item)
        {
            ThrowIfCannotModify();

            if (_internalCollection.Count == 0)
                return false;

            var index = _internalCollection.IndexOf(item);

            if (index == -1)
                return false;

            // the stored instance, not the argument: they can be only equal, but tracked is the stored one
            var storedItem = _internalCollection[index];

            RaiseCountChanging();

            _internalCollection.RemoveAt(index);

            RaiseCountChanged();
            UntrackChanges(storedItem);
            RaiseRemoving(storedItem, index);

            return true;
        }

        /// <inheritdoc/>
        public void RemoveAt(int index)
        {
            ThrowIfCannotModify();

            // also validates the index before any notification
            var item = _internalCollection[index];

            RaiseCountChanging();

            _internalCollection.RemoveAt(index);

            RaiseCountChanged();
            UntrackChanges(item);
            RaiseRemoving(item, index);
        }

        /// <inheritdoc/>
        public void Clear()
        {
            ThrowIfCannotModify();

            if (_internalCollection.Count == 0)
                return;

            UntrackChanges(_internalCollection);

            RaiseCountChanging();

            _internalCollection.Clear();

            RaiseCountChanged();
            RaiseReset();
        }

        /// <inheritdoc/>
        public IEnumerator<TItem> GetEnumerator()
        {
            return _internalCollection.GetEnumerator();
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return _internalCollection.GetEnumerator();
        }

        /// <inheritdoc/>
        public void CopyTo(TItem[] array, int arrayIndex)
        {
            _internalCollection.CopyTo(array, arrayIndex);
        }

        //====================================================================================================//
        //==================================== Non-generic IList (read-only) =================================//

        /// <inheritdoc/>
        object IList.this[int index]
        {
            get => _internalCollection[index];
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
        int IList.IndexOf(object value) => NonGenericListHelper.IsCompatibleObject<TItem>(value) ? _internalCollection.IndexOf((TItem)value) : -1;

        /// <inheritdoc/>
        void ICollection.CopyTo(Array array, int index) => NonGenericListHelper.CopyTo(_internalCollection, array, index);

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
        //=========================================== Private members ========================================//

        /// <remarks>
        /// The items are copied to an array by the caller: a lazy sequence has to be enumerated only once
        /// (otherwise f.e. "Select(model => new ViewModel(model))" creates new instances on every enumeration),
        /// and the list itself can be passed as the items.
        /// </remarks>
        private void InsertItems(int index, TItem[] items)
        {
            if (items.Length == 0)
                return;

            RaiseCountChanging();

            if (_internalCollection is List<TItem> list)
            {
                list.InsertRange(index, items);
            }
            else
            {
                for (var i = 0; i < items.Length; i++)
                    _internalCollection.Insert(index + i, items[i]);
            }

            RaiseCountChanged();
            TrackChanges(items);
            RaiseAdding(items, index);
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ThrowIfCannotModify()
        {
            if (IsReadOnly)
                throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            CheckReentrancy();
        }
    }
}
