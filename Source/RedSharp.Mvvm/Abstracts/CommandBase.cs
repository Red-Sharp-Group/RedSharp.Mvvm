using System;
using System.Diagnostics;
using System.Windows.Input;
using RedSharp.General.Helpers;

namespace RedSharp.Mvvm.Abstracts
{
    /// <summary>
    /// Represents default "command" object, that extends <see cref="ObservableObject"/>
    /// </summary>
    /// <remarks>
    /// Doesn't directly implement <see cref="ICommand"/> - it is too complicated to separate the functionality later
    /// </remarks>
    public abstract class CommandBase : ObservableObject
    {
        /// <inheritdoc cref="ICommand.CanExecuteChanged"/>
        public event EventHandler CanExecuteChanged;

        /// <summary>
        /// Invokes the <see cref="CanExecuteChanged"/> event in try catch statement
        /// </summary>
        public void RaiseCanExecute() => CanExecuteChanged.InvokeSafe(this);

        /// <summary>
        /// Writes the exception thrown by the command delegate into the <see cref="Trace"/>
        /// </summary>
        protected static void TraceException(Exception exception)
        {
            Trace.WriteLine(exception.ToString());
        }

        /// <summary>
        /// Converts the <see cref="ICommand"/> parameter into the command argument
        /// </summary>
        /// <remarks>
        /// Null is accepted for reference and nullable types.
        /// <br/>Not null parameter of the wrong type is reported into the <see cref="Trace"/>.
        /// <br/>Null for non-nullable value types is not reported - UI frameworks often pass null before the parameter binding is resolved.
        /// </remarks>
        protected static bool TryCastParameter<TArgument>(object parameter, out TArgument argument)
        {
            argument = default;

            if (parameter is TArgument casted)
            {
                argument = casted;

                return true;
            }

            if (parameter == null)
                return default(TArgument) == null;

            Trace.WriteLine($"Command parameter of type \"{parameter.GetType().FullName}\" does not match the expected type \"{typeof(TArgument).FullName}\"");

            return false;
        }
    }
}
