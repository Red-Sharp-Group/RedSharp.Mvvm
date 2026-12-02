using System;
using RedSharp.General.Helpers;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Input;
using RedSharp.Mvvm.Abstracts;

namespace RedSharp.Mvvm.Commands
{
    public delegate Task ProgressCommandAction(IProgress<double> progress);

    /// <summary>
    /// Async arguments-less command implementation for the long task execution, 
    /// works with <see cref="Task"/> and <see cref="IProgress{double}"/>
    /// </summary>
    /// <remarks>
    /// The progress value is between 0.0 and 1.0
    /// </remarks>
    public class ProgressCommand : ProgressCommandBase<double>, ICommand
    {
        private ProgressCommandAction _execute;
        private CommandPredicate _canExecute;

        public ProgressCommand(ProgressCommandAction execute, CommandPredicate canExecute = null)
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

            try
            {
                await AwaitWithRunningStateAsync(_execute.Invoke(InitializeProgressHandler()));
            }
            catch (Exception exception)
            {
                TraceException(exception);
            }
            finally
            {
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

    public delegate Task ProgressCommandAction<TArguments>(TArguments arguments, IProgress<double> progress);

    /// <summary>
    /// Async command with arguments implementation for the long task execution, 
    /// works with <see cref="Task"/> and <see cref="IProgress{double}"/>
    /// </summary>
    /// <remarks>
    /// The progress value is between 0.0 and 1.0
    /// </remarks>
    public class ProgressCommand<TArgument> : ProgressCommandBase<double>, ICommand
    {
        private ProgressCommandAction<TArgument> _execute;
        private CommandPredicate<TArgument> _canExecute;

        public ProgressCommand(ProgressCommandAction<TArgument> execute, CommandPredicate<TArgument> canExecute = null)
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

            try
            {
                await AwaitWithRunningStateAsync(_execute.Invoke(argument, InitializeProgressHandler()));
            }
            catch (Exception exception)
            {
                TraceException(exception);
            }
            finally
            {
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
