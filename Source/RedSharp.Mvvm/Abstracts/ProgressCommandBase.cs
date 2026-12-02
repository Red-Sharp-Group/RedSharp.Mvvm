using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;

namespace RedSharp.Mvvm.Abstracts
{
    /// <summary>
    /// The prototype of long executing command with usage of the <see cref="IProgress{TParameter}"/> object for the progress reporting
    /// </summary>
    public abstract class ProgressCommandBase<TParameter> : AsyncCommandBase
    {
        /// <summary>
        /// Cached arguments "changING" for the <see cref="Progress"/> property
        /// </summary>
        public static readonly PropertyChangingEventArgs ProgressChanging = new PropertyChangingEventArgs(nameof(Progress));

        /// <summary>
        /// Cached arguments "changED" for the <see cref="Progress"/> property
        /// </summary>
        public static readonly PropertyChangedEventArgs ProgressChanged = new PropertyChangedEventArgs(nameof(Progress));

        private TParameter _progress;

        // Progress<T>.Report posts the value into the captured synchronization context, so, theoretically, a report
        // can be processed after ResetProgressValue (the execution is finished) or even during the next execution.
        // Every execution and every reset increments the version, the progress handler applies a report
        // only if its own version is still the current one, so late reports are ignored.
        // Increments are not atomic intentionally: executions are not concurrent (see AsyncCommandBase.IsExecuting).
        private int _executionVersion;

        /// <summary>
        /// Current progress of command execution
        /// </summary>
        public TParameter Progress
        {
            get => _progress;
            private set
            {
                value = CorrectProgressValue(value);

                if (EqualityComparer<TParameter>.Default.Equals(_progress, value))
                    return;

                RaisePropertyChanging(ProgressChanging);

                _progress = value;

                RaisePropertyChanged(ProgressChanged);
            }
        }

        /// <summary>
        /// Creates a new <see cref="IProgress{TParameter}"/> object for the current execution
        /// </summary>
        /// <remarks>
        /// <see cref="Progress{T}"/> posts reports into the captured synchronization context,
        /// so they can arrive after the execution is finished.
        /// <br/>Every execution gets its own handler, reports of the finished executions are ignored.
        /// </remarks>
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

        /// <summary>
        /// Sets <see cref="Progress"/> to default, all pending reports of the current execution will be ignored
        /// </summary>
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
