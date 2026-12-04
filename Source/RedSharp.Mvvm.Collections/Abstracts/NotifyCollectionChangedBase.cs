using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Collections.Enums;
using RedSharp.Mvvm.Collections.Helpers;
using RedSharp.Mvvm.Collections.Interfaces;
using RedSharp.Mvvm.Collections.Models;
using RedSharp.Mvvm.Collections.Properties;

namespace RedSharp.Mvvm.Collections.Abstracts
{
    public abstract class NotifyCollectionChangedBase<TItem> : INotifyCollectionChanged, INotifyItemChanging, INotifyItemChanged, INotifyPropertyChanging, INotifyPropertyChanged
    {
        public static readonly PropertyChangingEventArgs CountChangingArgs = new PropertyChangingEventArgs(nameof(ICollection.Count));
        public static readonly PropertyChangedEventArgs CountChangedArgs = new PropertyChangedEventArgs(nameof(ICollection.Count));

        public static readonly PropertyChangingEventArgs IndexerChanging = new PropertyChangingEventArgs(IndexerProperty);
        public static readonly PropertyChangedEventArgs IndexerChanged = new PropertyChangedEventArgs(IndexerProperty);

        public const string IndexerProperty = "Item[]";
        public const string IndexerPropertyFormat = "Item[{0}]";

        /// <summary>
        /// The index is not known by the collection.
        /// </summary>
        /// <remarks>
        /// Avoid it: WPF and Avalonia need indexes (f.e. WPF throws on a removal without index),
        /// it is left only for the collections that do not support indexes yet.
        /// </remarks>
        protected const int UnknownIndex = -1;

        /// <summary>
        /// The depth of the collection notifications currently being raised, see <see cref="CheckReentrancy"/>.
        /// </summary>
        private int _notificationDepth;


        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler CollectionChanged;


        /// <summary>
        /// Occurs on the beginning of property changing right before it is actually changed.
        /// </summary>
        public event PropertyChangingEventHandler PropertyChanging;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler PropertyChanged;


        /// <inheritdoc/>
        public event ItemChangingEventHandler ItemChanging;

        /// <inheritdoc/>
        public event ItemChangedEventHandler ItemChanged;


        private void ReRaiseItemPropertyChanging(object sender, PropertyChangingEventArgs arguments)
        {
            RaiseItemChanging(sender, arguments.PropertyName);
        }

        private void ReRaiseItemPropertyChanged(object sender, PropertyChangedEventArgs arguments)
        {
            RaiseItemChanged(sender, arguments.PropertyName);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private IList ToInterfaceList(IEnumerable<TItem> items)
        {
            if (items is IList casted)
                return casted;
            else
                return items.ToList();
        }

        /// <summary>
        /// The list with a single item for the <see cref="NotifyCollectionChangedEventArgs"/>.
        /// </summary>
        /// <remarks>
        /// Subscribers read the items through the non-generic <see cref="IList"/>, so the value is boxed anyway,
        /// a plain array is the cheapest option.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static IList ToSingleItemList(TItem item)
        {
            return new object[] { item };
        }

        /// <summary>
        /// The index of the item in a range, an unknown index stays unknown.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int ShiftIndex(int index, int offset)
        {
            return index < 0 ? index : index + offset;
        }

        private static void TraceException(Exception exception)
        {
            Trace.WriteLine(exception.ToString());
        }

        //====================================================================================================//
        //============================================ Reentrancy ============================================//

        /// <summary>
        /// True while the collection raises <see cref="CollectionChanged"/>, <see cref="PropertyChanging"/> or <see cref="PropertyChanged"/>.
        /// </summary>
        protected bool IsNotifying => _notificationDepth > 0;

        /// <summary>
        /// Throws if the collection is modified from a handler of its own notification.
        /// Has to be invoked at the beginning of every modifying method, before anything is changed or raised.
        /// </summary>
        /// <remarks>
        /// A nested modification is delivered to the subscribers before the outer one,
        /// so the subscribers that have not received the outer notification yet see the events out of order
        /// (f.e. WPF CollectionView throws or gets out of sync), the same applies to the property notifications:
        /// a modification from <see cref="PropertyChanging"/> invalidates indexes already calculated by the outer method.
        /// <br/>Unlike <see cref="System.Collections.ObjectModel.ObservableCollection{T}"/> there is no exception for a single subscriber,
        /// the rule is simple: no modifications during the notifications. Item notifications (<see cref="ItemChanging"/>, <see cref="ItemChanged"/>)
        /// are not restricted, the collection itself is not changing at that moment.
        /// </remarks>
        /// <exception cref="InvalidOperationException">The collection is raising its notifications.</exception>
        protected void CheckReentrancy()
        {
            if (_notificationDepth > 0)
                ThrowReentrancy();
        }

        /// <exception cref="InvalidOperationException">Always.</exception>
        protected static void ThrowReentrancy()
        {
            throw new InvalidOperationException(Resource.Exception_Reentrancy);
        }

        //====================================================================================================//
        //========================================= Items Changing ===========================================//

        protected void RaiseItemChanging(object item, string property)
        {
            if (ItemChanging == null)
                return;

            RaiseItemChanging(new ItemChangingEventArgs(item, property));
        }

        /// <remarks>
        /// Every subscriber is called separately, so an exception in one subscriber does not prevent others from being called.
        /// </remarks>
        protected void RaiseItemChanging(ItemChangingEventArgs arguments)
        {
            var handlers = ItemChanging;

            if (handlers == null)
                return;

            foreach (ItemChangingEventHandler handler in handlers.GetInvocationList())
            {
                try
                {
                    handler.Invoke(this, arguments);
                }
                catch (Exception exception)
                {
                    TraceException(exception);
                }
            }
        }

        protected void RaiseItemChanged(object item, string property)
        {
            if (ItemChanged == null)
                return;

            RaiseItemChanged(new ItemChangedEventArgs(item, property));
        }

        /// <remarks>
        /// Every subscriber is called separately, so an exception in one subscriber does not prevent others from being called.
        /// </remarks>
        protected void RaiseItemChanged(ItemChangedEventArgs arguments)
        {
            var handlers = ItemChanged;

            if (handlers == null)
                return;

            foreach (ItemChangedEventHandler handler in handlers.GetInvocationList())
            {
                try
                {
                    handler.Invoke(this, arguments);
                }
                catch (Exception exception)
                {
                    TraceException(exception);
                }
            }
        }


        /// <summary>
        /// Subscribes to the item notifications, so they are re-raised as <see cref="ItemChanging"/> and <see cref="ItemChanged"/>.
        /// </summary>
        /// <remarks>
        /// The check is done for every item, not for <typeparamref name="TItem"/>: a collection of <see cref="object"/>
        /// or of an interface can contain both notifying and not notifying items.
        /// <br/>Value types are ignored: an interface cast boxes a copy, so the subscription would be done to a temporary object.
        /// <br/>Duplicates are handled by the event itself: every occurrence of an item adds one subscription
        /// and every removal of an occurrence removes one, so an item stays tracked while at least one occurrence is in the collection.
        /// As a consequence, <see cref="ItemChanging"/> and <see cref="ItemChanged"/> are raised once per occurrence.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void TrackChanges(TItem item)
        {
            // folded into a constant by JIT for every TItem
            if (typeof(TItem).IsValueType || item == null)
                return;

            if (item is INotifyPropertyChanging changing)
                changing.PropertyChanging += ReRaiseItemPropertyChanging;

            if (item is INotifyPropertyChanged changed)
                changed.PropertyChanged += ReRaiseItemPropertyChanged;
        }

        /// <inheritdoc cref="TrackChanges(TItem)"/>
        /// <remarks>
        /// The items are enumerated only once, so a lazy sequence is not evaluated twice.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void TrackChanges(IEnumerable<TItem> items)
        {
            if (typeof(TItem).IsValueType)
                return;

            foreach (var item in items)
                TrackChanges(item);
        }


        /// <summary>
        /// Unsubscribes from the item notifications, the opposite of <see cref="TrackChanges(TItem)"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void UntrackChanges(TItem item)
        {
            if (typeof(TItem).IsValueType || item == null)
                return;

            if (item is INotifyPropertyChanging changing)
                changing.PropertyChanging -= ReRaiseItemPropertyChanging;

            if (item is INotifyPropertyChanged changed)
                changed.PropertyChanged -= ReRaiseItemPropertyChanged;
        }

        /// <inheritdoc cref="UntrackChanges(TItem)"/>
        /// <remarks>
        /// The items are enumerated only once, so a lazy sequence is not evaluated twice.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void UntrackChanges(IEnumerable<TItem> items)
        {
            if (typeof(TItem).IsValueType)
                return;

            foreach (var item in items)
                UntrackChanges(item);
        }

        //====================================================================================================//
        //======================================= Collection Changing ========================================//

        /// <summary>
        /// Invokes a <see cref="CollectionChanged"/>.
        /// </summary>
        /// <remarks>
        /// Every subscriber is called separately in the try {..} catch {..} statement,
        /// so an exception in one subscriber does not prevent others from being called.
        /// <br/> This method is here for the possibility to re-throw the arguments, please use another methods for the direct invocation, they are optimized.
        /// </remarks>
        protected void RaiseCollectionChanged(NotifyCollectionChangedEventArgs arguments)
        {
            var handlers = CollectionChanged;

            if (handlers == null)
                return;

            _notificationDepth++;

            try
            {
                foreach (NotifyCollectionChangedEventHandler handler in handlers.GetInvocationList())
                {
                    try
                    {
                        handler.Invoke(this, arguments);
                    }
                    catch (Exception exception)
                    {
                        TraceException(exception);
                    }
                }
            }
            finally
            {
                _notificationDepth--;
            }
        }

        /// <summary>
        /// Has to be invoked on single item adding, with the index of the item.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void RaiseAdding(TItem item, int index)
        {
            if (CollectionChanged == null)
                return;

            RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, ToSingleItemList(item), index));
        }

        /// <summary>
        /// Has to be invoked on range adding, after all items are added, with the index of the first item.
        /// </summary>
        /// <remarks>
        /// The notification depends on <see cref="SupportOptions.RangeNotificationMode"/>:
        /// one event, one event per item (in order, the item i at index + i) or a reset.
        /// </remarks>
        protected void RaiseAdding(IEnumerable<TItem> items, int index)
        {
            if (CollectionChanged == null)
                return;

            var list = ToInterfaceList(items);

            switch (SupportOptions.RangeNotificationMode)
            {
                case RangeNotificationMode.Package:
                    RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, list, index));
                    break;
                case RangeNotificationMode.Single:
                    for (var i = 0; i < list.Count; i++)
                        RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, list[i], ShiftIndex(index, i)));
                    break;
                default:
                    RaiseReset();
                    break;
            }
        }

        /// <summary>
        /// Has to be invoked on single item replacing (f.e. by indexer), with the index of the item.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void RaiseReplacing(TItem oldItem, TItem newItem, int index)
        {
            if (CollectionChanged == null)
                return;

            RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, ToSingleItemList(newItem), ToSingleItemList(oldItem), index));
        }

        /// <summary>
        /// Has to be invoked on range replacing, the counts of the old and new items have to be equal.
        /// </summary>
        /// <remarks>
        /// The notification depends on <see cref="SupportOptions.RangeNotificationMode"/>.
        /// </remarks>
        protected void RaiseReplacing(IEnumerable<TItem> oldItems, IEnumerable<TItem> newItems, int index)
        {
            if (CollectionChanged == null)
                return;

            var oldList = ToInterfaceList(oldItems);
            var newList = ToInterfaceList(newItems);

            switch (SupportOptions.RangeNotificationMode)
            {
                case RangeNotificationMode.Package:
                    // the constructor takes the new items first
                    RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, newList, oldList, index));
                    break;
                case RangeNotificationMode.Single:
                    for (var i = 0; i < newList.Count; i++)
                        RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, newList[i], oldList[i], ShiftIndex(index, i)));
                    break;
                default:
                    RaiseReset();
                    break;
            }
        }

        /// <summary>
        /// Has to be invoked on single item moving, indexes are necessary.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void RaiseMoving(TItem item, int oldIndex, int newIndex)
        {
            if (CollectionChanged == null)
                return;

            RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, ToSingleItemList(item), newIndex, oldIndex));
        }

        /// <summary>
        /// Has to be invoked on range moving, indexes are necessary.
        /// </summary>
        /// <remarks>
        /// The notification depends on <see cref="SupportOptions.RangeNotificationMode"/>.
        /// </remarks>
        protected void RaiseMoving(IEnumerable<TItem> items, int oldIndex, int newIndex)
        {
            if (CollectionChanged == null)
                return;

            var list = ToInterfaceList(items);

            switch (SupportOptions.RangeNotificationMode)
            {
                case RangeNotificationMode.Package:
                    RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, list, newIndex, oldIndex));
                    break;
                case RangeNotificationMode.Single:
                    // every event is applied to the state after the previous one:
                    // moving back - the items are taken one by one from the old position to the new one,
                    // moving forward - the first item of the rest is always at oldIndex and goes to the end of the new block
                    for (var i = 0; i < list.Count; i++)
                    {
                        if (newIndex < oldIndex)
                            RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, list[i], newIndex + i, oldIndex + i));
                        else
                            RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, list[i], newIndex + list.Count - 1, oldIndex));
                    }
                    break;
                default:
                    RaiseReset();
                    break;
            }
        }

        /// <summary>
        /// Has to be invoked on single item removing, with the index the item had.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void RaiseRemoving(TItem item, int index)
        {
            if (CollectionChanged == null)
                return;

            RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, ToSingleItemList(item), index));
        }

        /// <summary>
        /// Has to be invoked on range removing, after all items are removed, with the index of the first item.
        /// </summary>
        /// <remarks>
        /// The notification depends on <see cref="SupportOptions.RangeNotificationMode"/>,
        /// in the single mode every item is removed at the same index (the rest of the range shifts down).
        /// </remarks>
        protected void RaiseRemoving(IEnumerable<TItem> items, int index)
        {
            if (CollectionChanged == null)
                return;

            var list = ToInterfaceList(items);

            switch (SupportOptions.RangeNotificationMode)
            {
                case RangeNotificationMode.Package:
                    RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, list, index));
                    break;
                case RangeNotificationMode.Single:
                    for (var i = 0; i < list.Count; i++)
                        RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, list[i], index));
                    break;
                default:
                    RaiseReset();
                    break;
            }
        }

        /// <summary>
        /// Used for as Microsoft documentation says "dramatic changing" of the collection as clearing f.e.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void RaiseReset()
        {
            if (CollectionChanged == null)
                return;

            RaiseCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        //====================================================================================================//
        //======================================== Property Changing =========================================//

        /// <summary>
        /// Invokes a <see cref="PropertyChanging"/> for the input property name.
        /// </summary>
        protected void RaisePropertyChanging([CallerMemberName] string name = null)
        {
            var handlers = PropertyChanging;

            if (handlers == null)
                return;

            _notificationDepth++;

            try
            {
                handlers.InvokeSafe(this, name);
            }
            finally
            {
                _notificationDepth--;
            }
        }

        /// <summary>
        /// Invokes a <see cref="PropertyChanging"/> for the input arguments.
        /// </summary>
        /// <remarks>
        /// Raises in the try {..} catch {..} statements.
        /// <br/> This method is here for the possibility to re-throw the arguments, please use the another method for the direct invocation, it is optimized.
        /// </remarks>
        protected void RaisePropertyChanging(PropertyChangingEventArgs eventArguments)
        {
            var handlers = PropertyChanging;

            if (handlers == null)
                return;

            _notificationDepth++;

            try
            {
                handlers.InvokeSafe(this, eventArguments);
            }
            finally
            {
                _notificationDepth--;
            }
        }

        /// <summary>
        /// Invokes a <see cref="PropertyChanging"/> for the indexer.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void RaiseIndexerChanging(string key = null)
        {
            if (PropertyChanging == null)
                return;

            if (key != null)
                RaisePropertyChanging(string.Format(IndexerPropertyFormat, key));

            RaisePropertyChanging(IndexerChanging);
        }

        /// <summary>
        /// Invokes a <see cref="PropertyChanged"/> for the input property name.
        /// </summary>
        protected void RaisePropertyChanged([CallerMemberName] string name = null)
        {
            var handlers = PropertyChanged;

            if (handlers == null)
                return;

            _notificationDepth++;

            try
            {
                handlers.InvokeSafe(this, name);
            }
            finally
            {
                _notificationDepth--;
            }
        }

        /// <summary>
        /// Invokes a <see cref="PropertyChanged"/> for the input arguments.
        /// </summary>
        /// <remarks>
        /// Raises in the try {..} catch {..} statements.
        /// <br/> This method is here for the possibility to re-throw the arguments, please use the another method for the direct invocation, it is optimized.
        /// </remarks>
        protected void RaisePropertyChanged(PropertyChangedEventArgs eventArguments)
        {
            var handlers = PropertyChanged;

            if (handlers == null)
                return;

            _notificationDepth++;

            try
            {
                handlers.InvokeSafe(this, eventArguments);
            }
            finally
            {
                _notificationDepth--;
            }
        }

        /// <summary>
        /// Invokes a <see cref="PropertyChanged"/> for the indexer.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void RaiseIndexerChanged(string key = null)
        {
            if (PropertyChanged == null)
                return;

            if (key != null)
                RaisePropertyChanged(string.Format(IndexerPropertyFormat, key));

            RaisePropertyChanged(IndexerChanged);
        }
    }
}
