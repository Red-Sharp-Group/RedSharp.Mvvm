using System.Collections.Generic;
using System.ComponentModel;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Bindings.Abstracts;
using RedSharp.Mvvm.Bindings.Interfaces;
using RedSharp.Mvvm.Components.Interfaces;

namespace RedSharp.Mvvm.Bindings.Entities
{
    public class BindingComponent<TValue> : BindingExpressionBase<TValue>, IObservableComponent
    {
        private PropertyChangingEventArgs _propertyChangingArguments;
        private PropertyChangedEventArgs _propertyChangedArguments;

        public BindingComponent(IReadOnlyCollection<IBindingChain> chains, string propertyName) : base(chains)
        {
            ArgumentsGuard.ThrowIfNullOrEmpty(propertyName, nameof(propertyName));

            _propertyChangingArguments = new PropertyChangingEventArgs(propertyName);
            _propertyChangedArguments = new PropertyChangedEventArgs(propertyName);

            ForceUpdate();
        }

        public void OwnerPropertyChanging<TProperty>(TProperty value, string propertyName)
        { }

        public void OwnerPropertyChanged<TProperty>(TProperty value, string propertyName)
        { }

        protected override void OnFinalChainChanging() => RaisePropertyChanging(_propertyChangingArguments);

        protected override void OnFinalChainChanged() => RaisePropertyChanged(_propertyChangedArguments);
    }
}
