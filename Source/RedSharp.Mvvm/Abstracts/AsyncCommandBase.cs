using System.ComponentModel;
using System.Threading.Tasks;

namespace RedSharp.Mvvm.Abstracts
{
    /// <summary>
    /// Basic command object for a <see cref="Task"/> execution
    /// </summary>
    public abstract class AsyncCommandBase : CommandBase
    {
        /// <summary>
        /// The time of execution when the <see cref="IsRunning"/> should stay false.
        /// <br/>This prevents "blinking" of UI for short operations, which is annoying.
        /// </summary>
        public const int AcceptableDelayTime = 50; //milliseconds

        /// <summary>
        /// Cached arguments "changING" for the <see cref="IsRunning"/> property
        /// </summary>
        public static readonly PropertyChangingEventArgs IsRunningChanging = new PropertyChangingEventArgs(nameof(IsRunning));

        /// <summary>
        /// Cached arguments "changED" for the <see cref="IsRunning"/> property
        /// </summary>
        public static readonly PropertyChangedEventArgs IsRunningChanged = new PropertyChangedEventArgs(nameof(IsRunning));

        private bool _isRunning;
        private bool _isExecuting;

        /// <summary>
        /// True if the command is in the progress longer than <see cref="AcceptableDelayTime"/>
        /// </summary>
        /// <remarks>
        /// Visual state only, use <see cref="IsExecuting"/> for logical checks.
        /// </remarks>
        public bool IsRunning
        {
            get => _isRunning;
            protected set
            {
                if (_isRunning == value)
                    return;

                RaisePropertyChanging(IsRunningChanging);

                _isRunning = value;

                RaisePropertyChanged(IsRunningChanged);
                RaiseCanExecute();
            }
        }

        /// <summary>
        /// True from the start of the execution till its end, without any delay.
        /// </summary>
        /// <remarks>
        /// The command is not executable while it is executing.
        /// </remarks>
        protected bool IsExecuting => _isExecuting;

        /// <summary>
        /// Marks the command as executing, should be called before the execution delegate is invoked
        /// </summary>
        protected void BeginExecution()
        {
            _isExecuting = true;

            RaiseCanExecute();
        }

        /// <summary>
        /// Awaits the task, <see cref="IsRunning"/> is set only if the task takes longer than <see cref="AcceptableDelayTime"/>
        /// </summary>
        /// <remarks>
        /// Does not block the calling thread.
        /// </remarks>
        protected async Task AwaitWithRunningStateAsync(Task task)
        {
            if (!task.IsCompleted && await Task.WhenAny(task, Task.Delay(AcceptableDelayTime)) != task)
                IsRunning = true;

            await task;
        }

        /// <summary>
        /// Resets the execution state, should be called in the "finally" block
        /// </summary>
        protected void EndExecution()
        {
            _isExecuting = false;

            if (IsRunning)
                IsRunning = false; // raises CanExecuteChanged by itself
            else
                RaiseCanExecute();
        }
    }
}
