using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Abstracts;

namespace RedSharp.Mvvm.Commands
{
    public delegate Task ProgressCancellableCommandAction(IProgress<double> progress, CancellationToken token);

    /// <summary>
    /// Async arguments-less command implementation that can be canceled, 
    /// works with <see cref="Task"/> and <see cref="IProgress{double}"/> with <see cref="CancellationTokenSource"/>
    /// </summary>
    /// <remarks>
    /// The progress value is between 0.0 and 1.0
    /// </remarks>
    public class ProgressCancellableCommand : ProgressCancellableCommandBase<double>, ICommand
    {
        private ProgressCancellableCommandAction _execute;
        private CommandPredicate _canExecute;

        public ProgressCancellableCommand(ProgressCancellableCommandAction execute, CommandPredicate canExecute = null)
        {
            ArgumentsGuard.ThrowIfNull(execute, nameof(execute));

            _execute = execute;
            _canExecute = canExecute;
        }

        /// <inheritdoc cref="AsyncCommand.CanExecute"/>
        public bool CanExecute()
        {
            if (IsExecuting)
                return false;

            if (_canExecute == null)
                return true;

            try
            {
                return _canExecute.Invoke();
            }
            catch (Exception exception)
            {
                TraceException(exception);

                return false;
            }
        }

        /// <inheritdoc cref="AsyncCommand.ExecuteAsync"/>
        public async Task ExecuteAsync()
        {
            if (!CanExecute())
                return;

            BeginExecution();

            var token = InitializeCancelCommand();

            try
            {
                await AwaitWithRunningStateAsync(_execute.Invoke(InitializeProgressHandler(), token));
            }
            catch (OperationCanceledException exception)
            {
                // regular cancellation by the user is not an error
                if (!token.IsCancellationRequested)
                    TraceException(exception);
            }
            catch (Exception exception)
            {
                TraceException(exception);
            }
            finally
            {
                ResetCancelCommand();
                ResetProgressValue();

                EndExecution();
            }
        }

        bool ICommand.CanExecute(object parameter) => CanExecute();

        void ICommand.Execute(object parameter) => ExecuteAsync();

        protected override double CorrectProgressValue(double input)
        {
            return Math.Max(Math.Min(input, 1.0), 0.0);
        }
    }

    public delegate Task ProgressCancellableCommandAction<TArguments>(TArguments arguments, IProgress<double> progress, CancellationToken token);

    /// <summary>
    /// Async command with arguments implementation that can be canceled, 
    /// works with <see cref="Task"/> and <see cref="IProgress{double}"/> with <see cref="CancellationTokenSource"/>
    /// </summary>
    /// <remarks>
    /// The progress value is between 0.0 and 1.0
    /// </remarks>
    public class ProgressCancellableCommand<TArgument> : ProgressCancellableCommandBase<double>, ICommand
    {
        private ProgressCancellableCommandAction<TArgument> _execute;
        private CommandPredicate<TArgument> _canExecute;

        public ProgressCancellableCommand(ProgressCancellableCommandAction<TArgument> execute, CommandPredicate<TArgument> canExecute = null)
        {
            ArgumentsGuard.ThrowIfNull(execute, nameof(execute));

            _execute = execute;
            _canExecute = canExecute;
        }

        /// <inheritdoc cref="AsyncCommand{TArgument}.CanExecute(TArgument)"/>
        public bool CanExecute(TArgument argument)
        {
            if (IsExecuting)
                return false;

            if (_canExecute == null)
                return true;

            try
            {
                return _canExecute.Invoke(argument);
            }
            catch (Exception exception)
            {
                TraceException(exception);

                return false;
            }
        }

        /// <inheritdoc cref="AsyncCommand{TArgument}.ExecuteAsync(TArgument)"/>
        public async Task ExecuteAsync(TArgument argument)
        {
            if (!CanExecute(argument))
                return;

            BeginExecution();

            var token = InitializeCancelCommand();

            try
            {
                await AwaitWithRunningStateAsync(_execute.Invoke(argument, InitializeProgressHandler(), token));
            }
            catch (OperationCanceledException exception)
            {
                // regular cancellation by the user is not an error
                if (!token.IsCancellationRequested)
                    TraceException(exception);
            }
            catch (Exception exception)
            {
                TraceException(exception);
            }
            finally
            {
                ResetCancelCommand();
                ResetProgressValue();

                EndExecution();
            }
        }

        bool ICommand.CanExecute(object parameter)
        {
            return TryCastParameter(parameter, out TArgument argument) && CanExecute(argument);
        }

        void ICommand.Execute(object parameter)
        {
            if (TryCastParameter(parameter, out TArgument argument))
                ExecuteAsync(argument);
        }

        protected override double CorrectProgressValue(double input)
        {
            return Math.Max(Math.Min(input, 1.0), 0.0);
        }
    }
}
