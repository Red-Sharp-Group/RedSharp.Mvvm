using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using RedSharp.General.Abstracts;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Bindings.Interfaces;

namespace RedSharp.Mvvm.Bindings.Abstracts
{
    public abstract class BindingExpressionBase<TValue> : DisposableBaseSlim, IBindingExpression<TValue>
    {
        private IBindingChain[] _chains;
        private IBindingChain<TValue> _lastChain;
        private TValue _cachedValue;

        /// <inheritdoc/>
        public event PropertyChangingEventHandler PropertyChanging;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler PropertyChanged;

        public BindingExpressionBase(IReadOnlyCollection<IBindingChain> chains)
        {
            ArgumentsGuard.ThrowIfNullOrEmpty(chains, nameof(chains));

            _chains = new IBindingChain[chains.Count];

            var index = 0;

            foreach (var chain in chains)
            {
                _chains[index] = chain;

                var indexClosure = index;

                chain.ValueChanged += (sender, arguments) => OnChainValueUpdate(indexClosure);

                index++;
            }

            _lastChain = (IBindingChain<TValue>)_chains[_chains.Length - 1];
        }

        /// <inheritdoc/>
        public bool IsReadOnly
        {
            get
            {
                if (_lastChain == null)
                    return true;

                return _lastChain.IsReadOnly;
            }
        }

        /// <summary>
        /// <inheritdoc/>
        /// </summary>
        /// <remarks>
        /// The values is cached to be able to perform <see cref="INotifyPropertyChanging"/>
        /// </remarks>
        public TValue Value
        {
            get => _cachedValue;
            set
            {
                ThrowIfDisposed();

                _lastChain.Value = value;
            }
        }

        /// <summary>
        /// Recalculates all chains and the value, the notifications are raised in any case.
        /// </summary>
        /// <remarks>
        /// Unlike the regular update, it does not stop at a chain that reports no changes:
        /// a chain can report no changes because its value equals the initial default one
        /// (f.e. a converter returning false, or a missing target), while the next chains are not calculated yet.
        /// <br/>Also rereads the values changed without notifications.
        /// <br/>The exception thrown by a chain (f.e. by a converter or a property getter) is written into the <see cref="Trace"/>,
        /// the value stays the last successfully calculated one and no notifications are raised.
        /// </remarks>
        public void ForceUpdate()
        {
            ThrowIfDisposed();

            UpdateChains(0, true);
        }

        /// <summary>
        /// Performs cycle update from the changed chain to the last possible
        /// </summary>
        private void OnChainValueUpdate(int index) => UpdateChains(index, false);

        /// <summary>
        /// Updates the chains after the <paramref name="index"/> one and then the cached value.
        /// </summary>
        /// <remarks>
        /// The exceptions are written into the <see cref="Trace"/> instead of throwing:
        /// in the regular update the call comes from the target's notification, so there is nobody to catch it.
        /// <br/>On exception the cached value is not changed and no notifications are raised,
        /// the chains before the failed one stay updated.
        /// </remarks>
        /// <param name="index">The index of the changed chain.</param>
        /// <param name="force">When true does not stop at the chain that reports no changes.</param>
        private void UpdateChains(int index, bool force)
        {
            TValue newValue;

            try
            {
                for (int i = index + 1; i < _chains.Length; i++)
                {
                    if (!_chains[i].TryUpdateTarget(_chains[i - 1]) && !force)
                        return;
                }

                newValue = _lastChain.Value;
            }
            catch (Exception exception)
            {
                TraceException(exception);

                return;
            }

            OnFinalChainChanging();

            _cachedValue = newValue;

            OnFinalChainChanged();
        }

        /// <summary>
        /// Writes the exception thrown during the update into the <see cref="Trace"/>
        /// </summary>
        private static void TraceException(Exception exception)
        {
            Trace.WriteLine(exception.ToString());
        }


        /// <summary>
        /// Should be called before the value is changed
        /// </summary>
        /// <remarks>
        /// Performs call in try catch statement.
        /// <br/>This version is for the cases when the property is repetitive so arguments was pre-cached
        /// </remarks>
        protected void RaisePropertyChanging(PropertyChangingEventArgs arguments) => PropertyChanging.InvokeSafe(this, arguments);

        /// <summary>
        /// Should be called after the value is changed
        /// </summary>
        /// <remarks>
        /// Performs call in try catch statement.
        /// <br/>This version is for the cases when the property is repetitive so arguments was pre-cached
        /// </remarks>
        protected void RaisePropertyChanged(PropertyChangedEventArgs arguments) => PropertyChanged.InvokeSafe(this, arguments);


        protected abstract void OnFinalChainChanging();

        protected abstract void OnFinalChainChanged();


        protected override void InternalDispose(bool manual)
        {
            for (int i = 0; i < _chains.Length; i++)
                _chains[i].Dispose();

            _chains = null;
            _lastChain = null;
            _cachedValue = default;
        }
    }
}
