using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Abstracts;

namespace RedSharp.Mvvm.Commands
{
    public delegate Task AsyncCancellableCommandAction(CancellationToken token);

    /// <summary>
    /// Async arguments-less command implementation that can be canceled, 
    /// works with <see cref="Task"/> and <see cref="CancellationTokenSource"/>
    /// </summary>
    public class AsyncCancellableCommand : AsyncCancellableCommandBase, ICommand
    {
        private AsyncCancellableCommandAction _execute;
        private CommandPredicate _canExecute;

        public AsyncCancellableCommand(AsyncCancellableCommandAction execute, CommandPredicate canExecute = null)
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
                await AwaitWithRunningStateAsync(_execute.Invoke(token));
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

                EndExecution();
            }
        }

        bool ICommand.CanExecute(object parameter) => CanExecute();

        void ICommand.Execute(object parameter) => ExecuteAsync();
    }


    public delegate Task AsyncCancellableCommandAction<TArguments>(TArguments arguments, CancellationToken token);

    /// <summary>
    /// Async command with arguments implementation that can be canceled, 
    /// works with <see cref="Task"/> and <see cref="CancellationTokenSource"/>
    /// </summary>
    public class AsyncCancellableCommand<TArgument> : AsyncCancellableCommandBase, ICommand
    {
        private AsyncCancellableCommandAction<TArgument> _execute;
        private CommandPredicate<TArgument> _canExecute;

        public AsyncCancellableCommand(AsyncCancellableCommandAction<TArgument> execute, CommandPredicate<TArgument> canExecute = null)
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
                await AwaitWithRunningStateAsync(_execute.Invoke(argument, token));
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
    }
}
