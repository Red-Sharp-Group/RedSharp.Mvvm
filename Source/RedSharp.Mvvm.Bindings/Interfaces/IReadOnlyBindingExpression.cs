using System;
using System.ComponentModel;
using RedSharp.General.Interfaces;

namespace RedSharp.Mvvm.Bindings.Interfaces
{
    /// <summary>
    /// Read only implementation of the binding functionality, 
    /// represents some kind of observable object, so the <see cref="Value"/> can be observed like in view-model object
    /// </summary>
    /// <remarks>
    /// The expression is subscribed to the observed objects, so they keep it alive.
    /// <br/>Currently disposing is the responsibility of the user: the expression that is not disposed
    /// lives as long as the observed objects and keeps reacting on their changes.
    /// </remarks>
    public interface IReadOnlyBindingExpression<out TValue> : INotifyPropertyChanging, INotifyPropertyChanged, IDisposable, IIndicateObjectDisposed
    {
        /// <summary>
        /// Current value of the last chain of the binding expression
        /// </summary>
        TValue Value { get; }
    }
}
