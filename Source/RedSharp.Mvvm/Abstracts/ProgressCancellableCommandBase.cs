using System;
using System.Collections.Generic;
using System.Threading;

namespace RedSharp.Mvvm.Abstracts
{
    /// <summary>
    /// The basic command that can report progress and can be canceled
    /// </summary>
    public abstract class ProgressCancellableCommandBase<TParameter> : AsyncCancellableCommandBase
    {
        private TParameter _progress;

        // Protects from late progress reports, see the same field in ProgressCommandBase<TParameter>
        private int _executionVersion;

        /// <inheritdoc cref="ProgressCommandBase{TParameter}.Progress"/>
        public TParameter Progress
        {
            get => _progress;
            private set
            {
                if (IsCanceling)
                    return;

                value = CorrectProgressValue(value);

                if (EqualityComparer<TParameter>.Default.Equals(_progress, value))
                    return;

                RaisePropertyChanging(ProgressCommandBase<TParameter>.ProgressChanging);

                _progress = value;

                RaisePropertyChanged(ProgressCommandBase<TParameter>.ProgressChanged);
            }
        }

        /// <inheritdoc cref="ProgressCommandBase{TParameter}.InitializeProgressHandler"/>
        protected IProgress<TParameter> InitializeProgressHandler()
        {
            _executionVersion++;

            var version = _executionVersion;

            return new Progress<TParameter>(value =>
            {
                if (version == Volatile.Read(ref _executionVersion))
                    Progress = value;
            });
        }

        /// <inheritdoc cref="ProgressCommandBase{TParameter}.ResetProgressValue"/>
        protected void ResetProgressValue()
        {
            _executionVersion++;

            Progress = GetDefaultProgressValue();
        }

        protected virtual TParameter GetDefaultProgressValue()
        {
            return default;
        }

        protected virtual TParameter CorrectProgressValue(TParameter input)
        {
            return input;
        }
    }
}
