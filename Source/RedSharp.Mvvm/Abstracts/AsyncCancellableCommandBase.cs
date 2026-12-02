using System.ComponentModel;
using System.Threading;
using System.Windows.Input;

namespace RedSharp.Mvvm.Abstracts
{
    public class AsyncCancellableCommandBase : AsyncCommandBase
    {
        /// <summary>
        /// The simplest implementation of cancel command
        /// </summary>
        private class InternalCancelCommand : CommandBase, ICommand
        {
            private readonly AsyncCancellableCommandBase _owner;

            public InternalCancelCommand(AsyncCancellableCommandBase owner)
            {
                _owner = owner;
            }

            public CancellationTokenSource CancellationTokenSource { get; set; }

            public bool CanExecute(object parameter)
            {
                return CancellationTokenSource != null && !CancellationTokenSource.IsCancellationRequested;
            }

            public void Execute(object parameter)
            {
                if (!CanExecute(parameter))
                    return;

                // set before the cancellation, so the flag is already true when the execution observes the cancellation
                _owner.IsCanceling = true;

                CancellationTokenSource.Cancel();

                RaiseCanExecute();
            }
        }

        /// <summary>
        /// Cached arguments "changING" for the <see cref="IsCanceling"/> property
        /// </summary>
        public static readonly PropertyChangingEventArgs IsCancelingChanging = new PropertyChangingEventArgs(nameof(IsCanceling));

        /// <summary>
        /// Cached arguments "changED" for the <see cref="IsCanceling"/> property
        /// </summary>
        public static readonly PropertyChangedEventArgs IsCancelingChanged = new PropertyChangedEventArgs(nameof(IsCanceling));

        private bool _isCanceling;

        private InternalCancelCommand _cancelCommand;

        public AsyncCancellableCommandBase()
        {
            _cancelCommand = new InternalCancelCommand(this);
        }

        /// <summary>
        /// True if the command is in the progress and was canceled
        /// </summary>
        public bool IsCanceling
        {
            get => _isCanceling;
            private set
            {
                if (_isCanceling == value)
                    return;

                RaisePropertyChanging(IsCancelingChanging);

                _isCanceling = value;

                RaisePropertyChanged(IsCancelingChanged);
            }
        }

        /// <summary>
        /// Sub command to cancel the main command execution
        /// </summary>
        public ICommand CancelCommand => _cancelCommand;

        /// <summary>
        /// Sets a new instance of the <see cref="CancellationTokenSource"/> into the cancel command
        /// </summary>
        protected CancellationToken InitializeCancelCommand()
        {
            var tokenSource = new CancellationTokenSource();

            _cancelCommand.CancellationTokenSource = tokenSource;

            _cancelCommand.RaiseCanExecute();

            return tokenSource.Token;
        }

        /// <summary>
        /// Resets the cancel state
        /// </summary>
        protected void ResetCancelCommand()
        {
            _cancelCommand.CancellationTokenSource?.Dispose();
            _cancelCommand.CancellationTokenSource = null;

            _cancelCommand.RaiseCanExecute();

            IsCanceling = false;
        }
    }
}
