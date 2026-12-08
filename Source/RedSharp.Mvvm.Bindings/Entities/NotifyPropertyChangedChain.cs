using System;
using System.ComponentModel;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Bindings.Abstracts;
using RedSharp.Mvvm.Bindings.Interfaces;
using RedSharp.Mvvm.Components.Interfaces;

namespace RedSharp.Mvvm.Bindings.Entities
{
    /// <summary>
    /// The chain that operates with observable objects
    /// </summary>
    public class NotifyPropertyChangedChain<TTarget, TValue> : BindingChainBase<TValue> where TTarget : INotifyPropertyChanged
    {
        private TTarget _target;
        private IPropertyAccessor<TTarget, TValue> _accessor;

        public NotifyPropertyChangedChain(IPropertyAccessor<TTarget, TValue> accessor)
        {
            ArgumentsGuard.ThrowIfNull(accessor, nameof(accessor));

            _accessor = accessor;
        }

        /// <inheritdoc/>
        public override bool IsReadOnly => _accessor.IsReadOnly;

        /// <inheritdoc/>
        public override TValue Value
        {
            get
            {
                if (_target != null)
                    return _accessor.Get(_target);

                return default;
            }
            set
            {
                ThrowIfDisposed();
                ThrowIfReadOnly();

                if (_target != null)
                    _accessor.Set(_target, value);
            }
        }

        /// <inheritdoc/>
        public override bool TryUpdateTarget(IBindingChain previousChain)
        {
            ThrowIfDisposed();

            var previousTarget = _target;

            if (_target != null)
                _target.PropertyChanged -= OnTargetPropertyChanged;

            if (previousChain != null && previousChain.Value is TTarget castedTarget)
                _target = castedTarget;
            else
                _target = default;

            if (_target != null)
                _target.PropertyChanged += OnTargetPropertyChanged;

            // by reference: the target with overridden Equals can be "equal" to the previous one, but has another values
            return !ReferenceEquals(_target, previousTarget);
        }

        private void OnTargetPropertyChanged(object sender, PropertyChangedEventArgs arguments)
        {
            // null or empty name means "all properties changed", see PropertyChangedEventArgs.PropertyName
            if (string.IsNullOrEmpty(arguments.PropertyName) || arguments.PropertyName == _accessor.Name)
                RaiseValueChanged();
        }

        protected override void InternalDispose(bool manual)
        {
            if (_target != null)
                _target.PropertyChanged -= OnTargetPropertyChanged;

            _target = default;
        }
    }
}
