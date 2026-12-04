using System.Collections.Generic;
using System.Collections.Specialized;

namespace RedSharp.Mvvm.Collections.Interfaces
{
    /// <summary>
    /// Base interface for all "notifiable" collections.
    /// </summary>
    /// <remarks>
    /// Fixes the "mistake" of the system library, where <see cref="INotifyCollectionChanged"/>
    /// and <see cref="IEnumerable{T}"/> exist separately.
    /// </remarks>
    public interface IObservableEnumerable<out TItem> : INotifyCollectionChanged, INotifyItemChanging, INotifyItemChanged, IEnumerable<TItem>
    { }
}
