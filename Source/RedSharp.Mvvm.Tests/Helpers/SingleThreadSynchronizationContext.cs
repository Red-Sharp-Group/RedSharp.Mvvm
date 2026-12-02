using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace RedSharp.Mvvm.Tests.Helpers
{
    /// <summary>
    /// Minimal single-threaded synchronization context, imitates UI dispatcher:
    /// all posted callbacks are executed one by one on the dedicated thread in FIFO order.
    /// </summary>
    public sealed class SingleThreadSynchronizationContext : SynchronizationContext
    {
        private readonly BlockingCollection<(SendOrPostCallback Callback, object State)> _queue;
        private int _threadId;

        private SingleThreadSynchronizationContext()
        {
            _queue = new BlockingCollection<(SendOrPostCallback, object)>();
        }

        public override void Post(SendOrPostCallback callback, object state)
        {
            if (!_queue.IsAddingCompleted)
                _queue.Add((callback, state));
        }

        public override void Send(SendOrPostCallback callback, object state)
        {
            if (Environment.CurrentManagedThreadId == _threadId)
            {
                callback(state);

                return;
            }

            using (var done = new ManualResetEventSlim())
            {
                Post(_ =>
                {
                    callback(state);
                    done.Set();
                }, null);

                done.Wait();
            }
        }

        /// <summary>
        /// Runs the body on the dedicated thread with this context installed,
        /// returns when the body is finished and all queued callbacks are processed
        /// </summary>
        public static void Run(Func<Task> body)
        {
            var context = new SingleThreadSynchronizationContext();
            var exception = default(Exception);

            var thread = new Thread(() =>
            {
                context._threadId = Environment.CurrentManagedThreadId;

                SetSynchronizationContext(context);

                var task = body();

                task.ContinueWith(_ => context._queue.CompleteAdding(), TaskScheduler.Default);

                foreach (var item in context._queue.GetConsumingEnumerable())
                    item.Callback(item.State);

                try
                {
                    task.GetAwaiter().GetResult();
                }
                catch (Exception caught)
                {
                    exception = caught;
                }
            });

            thread.Start();
            thread.Join();

            if (exception != null)
                throw exception;
        }
    }
}
