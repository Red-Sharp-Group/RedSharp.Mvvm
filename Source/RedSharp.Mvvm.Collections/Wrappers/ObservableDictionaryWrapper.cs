using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Collections.Abstracts;
using RedSharp.Mvvm.Collections.Helpers;
using RedSharp.Mvvm.Collections.Interfaces;
using RedSharp.Mvvm.Collections.Models;
using RedSharp.Mvvm.Collections.Properties;
using RedSharp.Mvvm.Collections.Utils;

namespace RedSharp.Mvvm.Collections.Wrappers
{
    /// <summary>
    /// A simple wrapper that implements <see cref="IObservableDictionary{TKey, TValue}"/>.
    /// </summary>
    /// <remarks>
    /// I have to warn you that this is a wrapper object with an additional functionality,
    /// so it may require more actions to do the same things.
    /// <br/>
    /// <br/>The pairs are duplicated in an internal list in the insertion order, the order of the wrapped dictionary is ignored
    /// (f.e. the order of <see cref="Dictionary{TKey, TValue}"/> changes after removals, the sorting of <see cref="SortedDictionary{TKey, TValue}"/> is not applied).
    /// The list provides indexes for the notifications (WPF and Avalonia need them) and the read-only non-generic <see cref="IList"/>.
    /// <br/><see cref="Keys"/> and <see cref="Values"/> are projections of the same list without their own storage,
    /// so an item has the same index in all three collections and every modification is notified by all of them with that index.
    /// <br/>Costs: one more pair per item, <see cref="Remove(TKey)"/> and the replacement by the indexer are O(n),
    /// the reading by a key stays as fast as in the wrapped dictionary.
    /// <br/>The wrapped dictionary must not be modified directly, the changes are not visible to the wrapper.
    /// <br/>
    /// <br/>The values are tracked by <see cref="Values"/>, their notifications are also raised by the dictionary itself
    /// (<see cref="KeyValuePair{TKey, TValue}"/> is a structure and cannot be tracked).
    /// </remarks>
    public class ObservableDictionaryWrapper<TKey, TValue> : NotifyCollectionChangedBase<KeyValuePair<TKey, TValue>>, IObservableDictionary<TKey, TValue>, IList
    {
        /// <summary>
        /// A read-only projection of the pairs (the keys or the values), the notifications are raised by the dictionary.
        /// </summary>
        /// <remarks>
        /// The internal methods let the dictionary raise the protected notifications of the projection,
        /// it is the "Public Morozov" anti-pattern, but the type is private, so nobody else can use them.
        /// </remarks>
        private sealed class Projection<TItem> : NotifyCollectionChangedBase<TItem>, ICollection<TItem>, IReadOnlyObservableList<TItem>, IList
        {
            private readonly List<KeyValuePair<TKey, TValue>> _items;
            private readonly Func<KeyValuePair<TKey, TValue>, TItem> _selector;
            private readonly Func<TItem, bool> _contains;
            private readonly IEqualityComparer<TItem> _comparer;

            /// <param name="contains">The fast check of the dictionary (f.e. <see cref="IDictionary{TKey, TValue}.ContainsKey(TKey)"/>).</param>
            /// <param name="comparer">The same equality as <paramref name="contains"/> uses, for the search of an index.</param>
            public Projection(List<KeyValuePair<TKey, TValue>> items, Func<KeyValuePair<TKey, TValue>, TItem> selector, Func<TItem, bool> contains, IEqualityComparer<TItem> comparer)
            {
                _items = items;
                _selector = selector;
                _contains = contains;
                _comparer = comparer;

                TrackChanges(this);
            }

            public TItem this[int index] => _selector(_items[index]);

            public int Count => _items.Count;

            public bool IsReadOnly => true;

            public bool Contains(TItem item) => _contains(item);

            public void CopyTo(TItem[] array, int arrayIndex)
            {
                ArgumentsGuard.ThrowIfNull(array, nameof(array));
                NumericGuard.ThrowIfLessZero(arrayIndex, nameof(arrayIndex));
                NumericGuard.ThrowIfGreater(_items.Count, array.Length - arrayIndex, nameof(arrayIndex));

                for (var i = 0; i < _items.Count; i++)
                    array[arrayIndex + i] = _selector(_items[i]);
            }

            public IEnumerator<TItem> GetEnumerator()
            {
                // the enumerator of the list throws if the dictionary is modified during the enumeration
                foreach (var pair in _items)
                    yield return _selector(pair);
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public void Add(TItem item) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            public bool Remove(TItem item) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            public void Clear() => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            //================================================================================================//
            //================================== Non-generic IList (read-only) ===============================//

            object IList.this[int index]
            {
                get => this[index];
                set => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);
            }

            bool IList.IsReadOnly => true;

            bool IList.IsFixedSize => true;

            bool ICollection.IsSynchronized => false;

            object ICollection.SyncRoot => this;

            bool IList.Contains(object value) => NonGenericListHelper.IsCompatibleObject<TItem>(value) && _contains((TItem)value);

            int IList.IndexOf(object value)
            {
                if (!NonGenericListHelper.IsCompatibleObject<TItem>(value))
                    return -1;

                for (var i = 0; i < _items.Count; i++)
                    if (_comparer.Equals(_selector(_items[i]), (TItem)value))
                        return i;

                return -1;
            }

            void ICollection.CopyTo(Array array, int index) => NonGenericListHelper.CopyTo(this, array, index);

            int IList.Add(object value) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            void IList.Insert(int index, object value) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            void IList.Remove(object value) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            void IList.RemoveAt(int index) => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            void IList.Clear() => throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            //================================================================================================//
            //=================================== Notifications by the owner =================================//

            public bool InternalIsNotifying => IsNotifying;

            public void InternalRaiseCountChanging()
            {
                RaisePropertyChanging(CountChangingArgs);
                RaisePropertyChanging(IndexerChanging);
            }

            public void InternalRaiseCountChanged()
            {
                RaisePropertyChanged(CountChangedArgs);
                RaisePropertyChanged(IndexerChanged);
            }

            public void InternalRaiseIndexerChanging() => RaisePropertyChanging(IndexerChanging);

            public void InternalRaiseIndexerChanged() => RaisePropertyChanged(IndexerChanged);

            public void InternalRaiseAdding(TItem item, int index)
            {
                TrackChanges(item);
                RaiseAdding(item, index);
            }

            public void InternalRaiseAdding(IList<TItem> items, int index)
            {
                TrackChanges(items);
                RaiseAdding(items, index);
            }

            public void InternalRaiseReplacing(TItem oldItem, TItem newItem, int index)
            {
                UntrackChanges(oldItem);
                TrackChanges(newItem);
                RaiseReplacing(oldItem, newItem, index);
            }

            public void InternalRaiseRemoving(TItem item, int index)
            {
                UntrackChanges(item);
                RaiseRemoving(item, index);
            }

            public void InternalUntrack(TItem item) => UntrackChanges(item);

            public void InternalUntrackAll() => UntrackChanges(this);

            public void InternalTrackAll() => TrackChanges(this);

            public void InternalRaiseReset() => RaiseReset();
        }

        private readonly IDictionary<TKey, TValue> _internalCollection;

        /// <summary>
        /// The same pairs in the insertion order, the stored instances of the keys and the values.
        /// </summary>
        private readonly List<KeyValuePair<TKey, TValue>> _items;

        /// <summary>
        /// The key equality of the wrapped dictionary, to find in <see cref="_items"/> the pair of a key.
        /// </summary>
        private readonly IEqualityComparer<TKey> _keyComparer;

        private readonly Projection<TKey> _keys;
        private readonly Projection<TValue> _values;

        /// <summary>
        /// Creates an instance of a <see cref="Dictionary{TKey, TValue}"/> as an internal collection.
        /// </summary>
        public ObservableDictionaryWrapper() : this(new Dictionary<TKey, TValue>())
        { }

        /// <param name="internalCollection">The wrapped dictionary.</param>
        /// <param name="keyComparer">
        /// The key equality the wrapped dictionary uses, it is necessary to find the pair of a key in the internal list.
        /// If null, it is taken from <see cref="Dictionary{TKey, TValue}"/>, <see cref="SortedDictionary{TKey, TValue}"/>
        /// and <see cref="SortedList{TKey, TValue}"/>, otherwise <see cref="EqualityComparer{T}.Default"/> is used.
        /// <br/>A wrong equality does not break the wrapper, but every such modification raises a reset instead of a precise notification.
        /// </param>
        public ObservableDictionaryWrapper(IDictionary<TKey, TValue> internalCollection, IEqualityComparer<TKey> keyComparer = null)
        {
            ArgumentsGuard.ThrowIfNull(internalCollection, nameof(internalCollection));

            _internalCollection = internalCollection;
            _items = new List<KeyValuePair<TKey, TValue>>(internalCollection);
            _keyComparer = keyComparer ?? GetComparer(internalCollection);

            // the values are compared by the default equality, as a dictionary does in ContainsValue
            _keys = new Projection<TKey>(_items, pair => pair.Key, ContainsKey, _keyComparer);
            _values = new Projection<TValue>(_items, pair => pair.Value, ContainsValue, EqualityComparer<TValue>.Default);

            // the pairs cannot be tracked, so the dictionary re-raises the notifications of the values
            _values.ItemChanging += OnValueChanging;
            _values.ItemChanged += OnValueChanged;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Setting a new key is the same as <see cref="Add(TKey, TValue)"/>,
        /// setting an existing key is notified as a replacement (by the dictionary and <see cref="Values"/>).
        /// </remarks>
        public TValue this[TKey key]
        {
            get => _internalCollection[key];
            set
            {
                ThrowIfCannotModify();

                if (!_internalCollection.ContainsKey(key))
                {
                    AddItem(key, value);

                    return;
                }

                var index = IndexOfKey(key);
                var indexerKey = (object)key as string;

                RaiseIndexerChanging(indexerKey);

                _values.InternalRaiseIndexerChanging();

                _internalCollection[key] = value;

                if (index == -1)
                {
                    Resynchronize();

                    RaiseIndexerChanged(indexerKey);

                    _values.InternalRaiseIndexerChanged();

                    RaiseResetAll();

                    return;
                }

                var oldItem = _items[index];
                var newItem = new KeyValuePair<TKey, TValue>(oldItem.Key, value);

                _items[index] = newItem;

                RaiseIndexerChanged(indexerKey);

                _values.InternalRaiseIndexerChanged();
                _values.InternalRaiseReplacing(oldItem.Value, value, index);

                RaiseReplacing(oldItem, newItem, index);
            }
        }

        /// <inheritdoc/>
        ICollection<TKey> IDictionary<TKey, TValue>.Keys => _keys;

        /// <inheritdoc/>
        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => _keys;

        /// <summary>
        /// The observable collection of the dictionary keys, in the same order as the dictionary.
        /// </summary>
        /// <remarks>
        /// Also implements <see cref="IReadOnlyList{T}"/> and the read-only non-generic <see cref="IList"/>.
        /// </remarks>
        public IReadOnlyObservableCollection<TKey> Keys => _keys;

        /// <inheritdoc/>
        ICollection<TValue> IDictionary<TKey, TValue>.Values => _values;

        /// <inheritdoc/>
        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => _values;

        /// <summary>
        /// The observable collection of the dictionary values, in the same order as the dictionary.
        /// </summary>
        /// <remarks>
        /// Also implements <see cref="IReadOnlyList{T}"/> and the read-only non-generic <see cref="IList"/>.
        /// </remarks>
        public IReadOnlyObservableCollection<TValue> Values => _values;

        /// <inheritdoc/>
        public bool IsReadOnly => _internalCollection.IsReadOnly;

        /// <inheritdoc/>
        /// <remarks>
        /// Can be observed.
        /// </remarks>
        public int Count => _items.Count;

        /// <inheritdoc/>
        public void Add(TKey key, TValue value)
        {
            ThrowIfCannotModify();

            AddItem(key, value);
        }

        /// <inheritdoc/>
        public void Add(KeyValuePair<TKey, TValue> item)
        {
            Add(item.Key, item.Value);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Unlike <see cref="Add(TKey, TValue)"/> an existing key is skipped silently, the first pair of a key wins.
        /// </remarks>
        public void AddRange(IEnumerable<KeyValuePair<TKey, TValue>> items)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            // a lazy sequence has to be enumerated only once, and the dictionary itself can be passed as the items
            var candidates = items.ToArray();

            if (candidates.Length == 0)
                return;

            var index = _items.Count;
            var addedItems = new List<KeyValuePair<TKey, TValue>>(candidates.Length);

            foreach (var candidate in candidates)
            {
                if (_internalCollection.ContainsKey(candidate.Key))
                    continue;

                // raised before the first real change, so nothing is raised if every key exists
                if (addedItems.Count == 0)
                    RaiseCountChanging();

                _internalCollection.Add(candidate.Key, candidate.Value);
                _items.Add(candidate);

                addedItems.Add(candidate);
            }

            if (addedItems.Count == 0)
                return;

            RaiseCountChanged();

            _keys.InternalRaiseAdding(addedItems.Select(item => item.Key).ToList(), index);
            _values.InternalRaiseAdding(addedItems.Select(item => item.Value).ToList(), index);

            RaiseAdding(addedItems, index);
        }

        /// <inheritdoc/>
        public bool TryGetValue(TKey key, out TValue value)
        {
            return _internalCollection.TryGetValue(key, out value);
        }

        /// <inheritdoc/>
        public bool Contains(KeyValuePair<TKey, TValue> item)
        {
            return _internalCollection.TryGetValue(item.Key, out var value) && EqualityComparer<TValue>.Default.Equals(value, item.Value);
        }

        /// <inheritdoc/>
        public bool ContainsKey(TKey key)
        {
            return _internalCollection.ContainsKey(key);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// A pair is removed only if the value is equal too, as <see cref="ICollection{T}.Remove(T)"/> of a dictionary does.
        /// <br/>The removed pairs are scattered over the dictionary, so a notification is always raised per pair with its index,
        /// regardless of <see cref="SupportOptions.RangeNotificationMode"/>.
        /// </remarks>
        public void RemoveRange(IEnumerable<KeyValuePair<TKey, TValue>> items)
        {
            ThrowIfCannotModify();
            ArgumentsGuard.ThrowIfNull(items, nameof(items));

            if (_items.Count == 0)
                return;

            // copied: a lazy sequence over the dictionary itself (f.e. "Where(pair => pair.Value == null)")
            // would be enumerated while the dictionary is modified
            var candidates = items.ToArray();

            var removedItems = new List<KeyValuePair<TKey, TValue>>();
            var removedIndexes = new List<int>();
            var isSynchronized = true;
            var isChanging = false;

            foreach (var candidate in candidates)
            {
                if (!Contains(candidate))
                    continue;

                // raised before the first real change, so nothing is raised if nothing is removed
                if (!isChanging)
                {
                    RaiseCountChanging();

                    isChanging = true;
                }

                var index = IndexOfKey(candidate.Key);

                _internalCollection.Remove(candidate.Key);

                if (index == -1)
                {
                    isSynchronized = false;

                    continue;
                }

                // the stored pair, not the candidate: the key and the value can be only equal, but tracked are the stored ones
                removedItems.Add(_items[index]);
                removedIndexes.Add(index);

                _items.RemoveAt(index);
            }

            if (!isSynchronized)
            {
                UntrackRemoved(removedItems);
                Resynchronize();
                RaiseCountChanged();
                RaiseResetAll();

                return;
            }

            if (!isChanging)
                return;

            RaiseCountChanged();

            for (var i = 0; i < removedItems.Count; i++)
                RaiseRemovingAll(removedItems[i], removedIndexes[i]);
        }

        /// <inheritdoc/>
        public bool Remove(TKey key)
        {
            ThrowIfCannotModify();

            if (!_internalCollection.ContainsKey(key))
                return false;

            RemoveItem(key);

            return true;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// The pair is removed only if the value is equal too, as <see cref="ICollection{T}.Remove(T)"/> of a dictionary does.
        /// </remarks>
        public bool Remove(KeyValuePair<TKey, TValue> item)
        {
            ThrowIfCannotModify();

            if (!Contains(item))
                return false;

            RemoveItem(item.Key);

            return true;
        }

        /// <inheritdoc/>
        public void Clear()
        {
            ThrowIfCannotModify();

            if (_items.Count == 0)
                return;

            RaiseCountChanging();

            _internalCollection.Clear();

            _keys.InternalUntrackAll();
            _values.InternalUntrackAll();

            _items.Clear();

            RaiseCountChanged();
            RaiseResetAll();
        }

        /// <inheritdoc/>
        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        /// <inheritdoc/>
        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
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
        bool IList.Contains(object value) => value is KeyValuePair<TKey, TValue> pair && Contains(pair);

        /// <inheritdoc/>
        int IList.IndexOf(object value) => value is KeyValuePair<TKey, TValue> pair && Contains(pair) ? IndexOfKey(pair.Key) : -1;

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

        private static IEqualityComparer<TKey> GetComparer(IDictionary<TKey, TValue> dictionary)
        {
            switch (dictionary)
            {
                case Dictionary<TKey, TValue> casted:
                    return casted.Comparer;
                case SortedDictionary<TKey, TValue> casted:
                    return new ComparerEqualityAdapter<TKey>(casted.Comparer);
                case SortedList<TKey, TValue> casted:
                    return new ComparerEqualityAdapter<TKey>(casted.Comparer);
                default:
                    return EqualityComparer<TKey>.Default;
            }
        }

        /// <summary>
        /// The index of the pair with the key equal by the equality of the wrapped dictionary.
        /// </summary>
        private int IndexOfKey(TKey key)
        {
            for (var i = 0; i < _items.Count; i++)
                if (_keyComparer.Equals(_items[i].Key, key))
                    return i;

            return -1;
        }

        private bool ContainsValue(TValue value)
        {
            var comparer = EqualityComparer<TValue>.Default;

            foreach (var pair in _items)
                if (comparer.Equals(pair.Value, value))
                    return true;

            return false;
        }

        /// <summary>
        /// Adds a new pair, the modification check is done by the caller.
        /// </summary>
        /// <exception cref="ArgumentException">The key already exists.</exception>
        private void AddItem(TKey key, TValue value)
        {
            // checked before the notifications, a failed adding must not raise anything
            if (_internalCollection.ContainsKey(key))
                throw new ArgumentException(Resource.Exception_KeyAlreadyExists, nameof(key));

            var index = _items.Count;
            var item = new KeyValuePair<TKey, TValue>(key, value);

            RaiseCountChanging();

            _internalCollection.Add(key, value);
            _items.Add(item);

            RaiseCountChanged();

            _keys.InternalRaiseAdding(key, index);
            _values.InternalRaiseAdding(value, index);

            RaiseAdding(item, index);
        }

        /// <summary>
        /// Removes the pair of an existing key, the modification check is done by the caller.
        /// </summary>
        private void RemoveItem(TKey key)
        {
            var index = IndexOfKey(key);

            RaiseCountChanging();

            _internalCollection.Remove(key);

            if (index == -1)
            {
                Resynchronize();
                RaiseCountChanged();
                RaiseResetAll();

                return;
            }

            // the stored pair, not the argument: the key can be only equal, but tracked is the stored one
            var item = _items[index];

            _items.RemoveAt(index);

            RaiseCountChanged();
            RaiseRemovingAll(item, index);
        }

        /// <summary>
        /// Rebuilds the list from the wrapped dictionary in its order, the fallback for an unknown key equality,
        /// when the pair of a key cannot be found in the list.
        /// </summary>
        /// <remarks>
        /// Raises nothing: the caller raises the "changing" notifications before the modification,
        /// the "changed" ones and <see cref="RaiseResetAll"/> after it.
        /// </remarks>
        private void Resynchronize()
        {
            _keys.InternalUntrackAll();
            _values.InternalUntrackAll();

            _items.Clear();
            _items.AddRange(_internalCollection);

            _keys.InternalTrackAll();
            _values.InternalTrackAll();
        }

        /// <summary>
        /// Untracks the pairs already removed from the list without notifications (a reset is raised instead).
        /// </summary>
        private void UntrackRemoved(List<KeyValuePair<TKey, TValue>> removedItems)
        {
            foreach (var item in removedItems)
            {
                _keys.InternalUntrack(item.Key);
                _values.InternalUntrack(item.Value);
            }
        }

        private void OnValueChanging(object sender, ItemChangingEventArgs arguments) => RaiseItemChanging(arguments);

        private void OnValueChanged(object sender, ItemChangedEventArgs arguments) => RaiseItemChanged(arguments);

        /// <summary>
        /// Has to be invoked at the beginning of every modifying method.
        /// </summary>
        /// <exception cref="NotSupportedException">The wrapped dictionary is read-only.</exception>
        /// <exception cref="InvalidOperationException">The dictionary, its keys or its values are raising their notifications.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ThrowIfCannotModify()
        {
            if (IsReadOnly)
                throw new NotSupportedException(Resource.Exception_ReadOnlyCollection);

            // keys and values raise their own notifications as a part of the dictionary modification
            if (IsNotifying || _keys.InternalIsNotifying || _values.InternalIsNotifying)
                ThrowReentrancy();
        }

        /// <summary>
        /// The count and the indexer change together for the dictionary and both projections,
        /// "Item[]" is necessary for the bindings to the indexer (f.e. "Items[key]").
        /// </summary>
        private void RaiseCountChanging()
        {
            _keys.InternalRaiseCountChanging();
            _values.InternalRaiseCountChanging();

            RaisePropertyChanging(CountChangingArgs);
            RaisePropertyChanging(IndexerChanging);
        }

        /// <inheritdoc cref="RaiseCountChanging"/>
        private void RaiseCountChanged()
        {
            _keys.InternalRaiseCountChanged();
            _values.InternalRaiseCountChanged();

            RaisePropertyChanged(CountChangedArgs);
            RaisePropertyChanged(IndexerChanged);
        }

        private void RaiseRemovingAll(KeyValuePair<TKey, TValue> item, int index)
        {
            _keys.InternalRaiseRemoving(item.Key, index);
            _values.InternalRaiseRemoving(item.Value, index);

            RaiseRemoving(item, index);
        }

        private void RaiseResetAll()
        {
            _keys.InternalRaiseReset();
            _values.InternalRaiseReset();

            RaiseReset();
        }
    }
}
