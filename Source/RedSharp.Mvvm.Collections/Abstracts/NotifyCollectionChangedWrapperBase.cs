using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using RedSharp.Mvvm.Collections.Interfaces;
using RedSharp.Mvvm.Collections.Models;

namespace RedSharp.Mvvm.Collections.Abstracts
{
    public abstract class NotifyCollectionChangedWrapperBase<TInput, TOutput> : NotifyCollectionChangedBase<TOutput>
    {
        /// <summary>
        /// A typed view over the items of <see cref="NotifyCollectionChangedEventArgs"/> or over the associated collection.
        /// </summary>
        /// <remarks>
        /// The items are not copied, the view enumerates the original collection.
        /// </remarks>
        public struct CollectionWrapper<TCastInput> : IEnumerable<TCastInput>
        {
            private class CastingEnumerator : IEnumerator<TCastInput>
            {
                private readonly IEnumerator _enumerator;

                public CastingEnumerator(IEnumerator enumerator)
                {
                    _enumerator = enumerator;
                }

                public TCastInput Current => (TCastInput)_enumerator.Current;

                object IEnumerator.Current => _enumerator.Current;

                public bool MoveNext() => _enumerator.MoveNext();

                public void Reset() => _enumerator.Reset();

                public void Dispose()
                {
                    // the non-generic enumerator can still be disposable, f.e. "yield" iterators with finally blocks
                    if (_enumerator is IDisposable disposable)
                        disposable.Dispose();
                }
            }

            private readonly IEnumerable _items;

            private int? _count;

            public CollectionWrapper(ICollection collection)
            {
                _items = collection;
                _count = null;
            }

            public CollectionWrapper(IEnumerable<TCastInput> enumerable)
            {
                _items = enumerable;
                _count = null;
            }

            /// <summary>
            /// The count of the items.
            /// </summary>
            /// <remarks>
            /// Calculated on the first call and cached: the wrapper lives only while a change is being processed,
            /// the wrapped items are not expected to change during that time.
            /// <br/>Free for collections, a plain sequence is enumerated once.
            /// <br/>The cache is stored in the struct, so a copy made before the first call (f.e. passed by value) calculates it again.
            /// </remarks>
            public int Count
            {
                get
                {
                    if (_count == null)
                        _count = CalculateCount();

                    return _count.Value;
                }
            }

            public IEnumerator<TCastInput> GetEnumerator()
            {
                if (_items == null)
                    return ((IEnumerable<TCastInput>)Array.Empty<TCastInput>()).GetEnumerator();

                if (_items is IEnumerable<TCastInput> typed)
                    return typed.GetEnumerator();

                var enumerator = _items.GetEnumerator();

                if (enumerator is IEnumerator<TCastInput> casted)
                    return casted;
                else
                    return new CastingEnumerator(enumerator);
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }

            private int CalculateCount()
            {
                switch (_items)
                {
                    case null:
                        return 0;
                    case ICollection collection:
                        return collection.Count;
                    case IReadOnlyCollection<TCastInput> collection:
                        return collection.Count;
                    case ICollection<TCastInput> collection:
                        return collection.Count;
                }

                var count = 0;

                foreach (var _ in _items)
                    count++;

                return count;
            }
        }

        private IEnumerable<TInput> _originalCollection;

        protected IEnumerable<TInput> AssociatedCollection => _originalCollection;

        protected virtual void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs arguments)
        {
            switch (arguments.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    if (arguments.NewItems != null)
                        InternalAddItems(new CollectionWrapper<TInput>(arguments.NewItems), arguments.NewStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Replace:
                    if (arguments.OldItems != null && arguments.NewItems != null)
                        InternalReplaceItems(new CollectionWrapper<TInput>(arguments.OldItems), new CollectionWrapper<TInput>(arguments.NewItems), arguments.NewStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Move:
                    if (arguments.NewItems != null)
                        InternalMoveItems(new CollectionWrapper<TInput>(arguments.NewItems), arguments.OldStartingIndex, arguments.NewStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Remove:
                    if (arguments.OldItems != null)
                        InternalRemoveItems(new CollectionWrapper<TInput>(arguments.OldItems), arguments.OldStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Reset:
                    // Reset means "the content changed dramatically", not "the collection is empty":
                    // f.e. range collections raise it after AddRange because WPF does not support range events,
                    // so the only correct reaction is to forget everything and read the collection again
                    InternalClearItems();

                    if (_originalCollection != null)
                        InternalAddItems(new CollectionWrapper<TInput>(_originalCollection), UnknownIndex);
                    break;
            }
        }

        protected virtual void OnItemChanging(object sender, ItemChangingEventArgs arguments)
        { }

        protected virtual void OnItemChanged(object sender, ItemChangedEventArgs arguments)
        { }

        protected void AssociateCollection(IEnumerable<TInput> collection)
        {
            if (_originalCollection != null)
                DissociateCollection();

            _originalCollection = collection;

            if (_originalCollection == null)
                return;

            if (_originalCollection is INotifyCollectionChanged)
                ((INotifyCollectionChanged)_originalCollection).CollectionChanged += OnCollectionChanged;

            if (_originalCollection is INotifyItemChanging)
                ((INotifyItemChanging)_originalCollection).ItemChanging += OnItemChanging;

            if (_originalCollection is INotifyItemChanged)
                ((INotifyItemChanged)_originalCollection).ItemChanged += OnItemChanged;

            InternalAddItems(new CollectionWrapper<TInput>(collection), UnknownIndex);
        }

        protected void DissociateCollection()
        {
            if (_originalCollection == null)
                return;

            if (_originalCollection is INotifyCollectionChanged)
                ((INotifyCollectionChanged)_originalCollection).CollectionChanged -= OnCollectionChanged;

            if (_originalCollection is INotifyItemChanging)
                ((INotifyItemChanging)_originalCollection).ItemChanging -= OnItemChanging;

            if (_originalCollection is INotifyItemChanged)
                ((INotifyItemChanged)_originalCollection).ItemChanged -= OnItemChanged;

            InternalClearItems();

            _originalCollection = null;
        }

        /// <summary>
        /// Items were added to the associated collection.
        /// </summary>
        /// <param name="startIndex">
        /// The index of the first added item, or <see cref="NotifyCollectionChangedBase{TItem}.UnknownIndex"/> if it is not known
        /// (f.e. a third-party collection, the initial filling or the refilling after a reset), then the items have to be treated as appended.
        /// </param>
        protected abstract void InternalAddItems(CollectionWrapper<TInput> items, int startIndex);

        /// <summary>
        /// Items of the associated collection were replaced.
        /// </summary>
        /// <param name="startIndex">
        /// The index of the first replaced item, or <see cref="NotifyCollectionChangedBase{TItem}.UnknownIndex"/> if the collection does not provide it,
        /// then the old items have to be found by value.
        /// </param>
        protected abstract void InternalReplaceItems(CollectionWrapper<TInput> oldItems, CollectionWrapper<TInput> newItems, int startIndex);

        /// <summary>
        /// Items of the associated collection were moved, the indexes are always provided.
        /// </summary>
        protected abstract void InternalMoveItems(CollectionWrapper<TInput> items, int oldStartIndex, int newStartIndex);

        /// <summary>
        /// Items were removed from the associated collection.
        /// </summary>
        /// <param name="startIndex">
        /// The index of the first removed item, or <see cref="NotifyCollectionChangedBase{TItem}.UnknownIndex"/> if the collection does not provide it,
        /// then the items have to be found by value.
        /// </param>
        protected abstract void InternalRemoveItems(CollectionWrapper<TInput> items, int startIndex);

        /// <summary>
        /// All items have to be removed: the collection is dissociated or the associated collection raised a Reset,
        /// in the last case the items are added again by <see cref="InternalAddItems"/> right after.
        /// </summary>
        protected abstract void InternalClearItems();
    }
}
