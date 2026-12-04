using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace RedSharp.Mvvm.Collections.Tests.Helpers
{
    /// <summary>
    /// Applies every <see cref="INotifyCollectionChanged.CollectionChanged"/> to its own copy, the way UI does it.
    /// </summary>
    /// <remarks>
    /// If the copy is equal to the collection after an operation, the events had the right items and indexes.
    /// Every event is checked strictly: the removed, replaced and moved items have to be at the given index.
    /// </remarks>
    public class NotificationReplayer
    {
        private readonly IEnumerable _source;

        public NotificationReplayer(IEnumerable source)
        {
            _source = source;

            Items = source.Cast<object>().ToList();

            ((INotifyCollectionChanged)source).CollectionChanged += OnCollectionChanged;
        }

        public List<object> Items { get; }

        public List<NotifyCollectionChangedEventArgs> Events { get; } = new List<NotifyCollectionChangedEventArgs>();

        private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs arguments)
        {
            Events.Add(arguments);

            switch (arguments.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    if (arguments.NewStartingIndex < 0)
                        Items.AddRange(arguments.NewItems.Cast<object>());
                    else
                        Items.InsertRange(arguments.NewStartingIndex, arguments.NewItems.Cast<object>());
                    break;
                case NotifyCollectionChangedAction.Remove:
                    CheckItemsAt(arguments.OldItems, arguments.OldStartingIndex);
                    Items.RemoveRange(arguments.OldStartingIndex, arguments.OldItems.Count);
                    break;
                case NotifyCollectionChangedAction.Replace:
                    CheckItemsAt(arguments.OldItems, arguments.NewStartingIndex);

                    for (var i = 0; i < arguments.NewItems.Count; i++)
                        Items[arguments.NewStartingIndex + i] = arguments.NewItems[i];
                    break;
                case NotifyCollectionChangedAction.Move:
                    CheckItemsAt(arguments.NewItems, arguments.OldStartingIndex);
                    Items.RemoveRange(arguments.OldStartingIndex, arguments.NewItems.Count);
                    Items.InsertRange(arguments.NewStartingIndex, arguments.NewItems.Cast<object>());
                    break;
                case NotifyCollectionChangedAction.Reset:
                    Items.Clear();
                    Items.AddRange(_source.Cast<object>());
                    break;
            }
        }

        private void CheckItemsAt(IList items, int index)
        {
            if (index < 0)
                throw new InvalidOperationException("The event has no index.");

            for (var i = 0; i < items.Count; i++)
                if (!ReferenceEquals(Items[index + i], items[i]) && !Equals(Items[index + i], items[i]))
                    throw new InvalidOperationException($"The item {items[i]} is not at the index {index + i}.");
        }
    }
}
