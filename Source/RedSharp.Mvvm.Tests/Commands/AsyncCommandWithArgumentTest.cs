using System;
using System.ComponentModel;
using System.Threading.Tasks;
using RedSharp.Mvvm.Abstracts;
using System.Windows.Input;
using RedSharp.Mvvm.Commands;

namespace RedSharp.Mvvm.Tests.Commands
{
    public class AsyncCommandWithArgumentTest
    {
        [Test]
        public void RaiseCanExecute_Call_CanExecuteChangedInvoked()
        {
            // Arrange
            var command = new AsyncCommand<int>(number => Task.CompletedTask);
            var eventInvoked = false;

            // Act
            command.CanExecuteChanged += (sender, arguments) => eventInvoked = true;
            command.RaiseCanExecute();

            // Assert
            Assert.That(eventInvoked, Is.True);
        }

        [Test]
        public void Execute_CallWithDefaultCanExecute_CallbackShouldBeInvoked()
        {
            // Arrange
            var executionInvoked = false;
            var command = new AsyncCommand<int>(number =>
            {
                executionInvoked = true;

                return Task.CompletedTask;
            });

            // Act
            command.ExecuteAsync(0).Wait();

            // Assert
            Assert.That(command.CanExecute(0), Is.True);
            Assert.That(executionInvoked, Is.True);
        }

        [Test]
        public void Execute_CallWithFalseCanExecute_CallbackIsNotInvoked()
        {
            // Arrange
            var executionInvoked = false;
            var command = new AsyncCommand<int>(number =>
            {
                executionInvoked = true;

                return Task.CompletedTask;
            }, number => false);

            // Act
            command.ExecuteAsync(0).Wait();

            // Assert
            Assert.That(command.CanExecute(0), Is.False);
            Assert.That(executionInvoked, Is.False);
        }

        [Test]
        public void Execute_CallThrowsException_NoExceptionOutside()
        {
            // Arrange
            var command = new AsyncCommand<int>(number => throw new Exception());

            // Act
            // Assert
            Assert.DoesNotThrow(() => command.ExecuteAsync(0).Wait());
        }

        //=======================================================================================================//

        [Test]
        public void Execute_CallFastCallback_IsRunningPropertyWasNotChanged()
        {
            // Arrange
            var command = new AsyncCommand<int>(number => Task.CompletedTask);
            var isRunningChanged = false;

            // Act
            command.PropertyChanged += (sender, argument) =>
            {
                if (argument.PropertyName == nameof(AsyncCommandBase.IsRunning))
                    isRunningChanged = true;
            };

            command.ExecuteAsync(0).Wait();

            // Assert
            Assert.That(isRunningChanged, Is.False);
        }

        [Test]
        public void Execute_CallDelayedCallback_IsRunningPropertyWasNotChanged()
        {
            // Arrange
            var command = new AsyncCommand<int>(number => Task.Delay(AsyncCommandBase.AcceptableDelayTime * 2));
            var isRunningChanged = false;
            var isRunningValue = false;
            var @delegate = default(PropertyChangedEventHandler);

            // Act
            @delegate = (sender, argument) =>
            {
                if (argument.PropertyName == nameof(AsyncCommandBase.IsRunning))
                {
                    isRunningChanged = true;
                    isRunningValue = command.IsRunning;

                    command.PropertyChanged -= @delegate;
                }
            };

            command.PropertyChanged += @delegate;

            command.ExecuteAsync(0).Wait();

            // Assert
            Assert.That(isRunningChanged, Is.True);
            Assert.That(isRunningValue, Is.True);
        }

        //=======================================================================================================//

        [Test]
        public void Execute_CallWithCustomCanExecuteMatchCondition_CallbackShouldBeInvoked()
        {
            // Arrange
            var executionInvoked = false;
            var command = new AsyncCommand<int>(number => 
            { 
                executionInvoked = true;

                return Task.CompletedTask;
            }, number => number < 100);

            // Act
            command.ExecuteAsync(0).Wait();

            // Assert
            Assert.That(command.CanExecute(0), Is.True);
            Assert.That(executionInvoked, Is.True);
        }

        [Test]
        public void Execute_CallWithCustomCanExecuteDoesNotMatchCondition_CallbackShouldNotBeInvoked()
        {
            // Arrange
            var executionInvoked = false;
            var command = new AsyncCommand<int>(number =>
            {
                executionInvoked = true;

                return Task.CompletedTask;
            }, number => number < 100);

            // Act
            command.ExecuteAsync(200).Wait();

            // Assert
            Assert.That(command.CanExecute(200), Is.False);
            Assert.That(executionInvoked, Is.False);
        }

        //=======================================================================================================//

        [Test]
        public void ICommandExecute_NullForReferenceType_CallbackShouldBeInvoked()
        {
            // Arrange
            var executionInvoked = false;
            var command = new AsyncCommand<string>(text => { executionInvoked = true; return Task.CompletedTask; });

            // Act
            ((ICommand)command).Execute(null);

            // Assert
            Assert.That(((ICommand)command).CanExecute(null), Is.True);
            Assert.That(executionInvoked, Is.True);
        }

        [Test]
        public void CanExecute_PredicateThrowsException_ReturnsFalseAndCallbackIsNotInvoked()
        {
            // Arrange
            var executionInvoked = false;
            var command = new AsyncCommand<int>(number => { executionInvoked = true; return Task.CompletedTask; }, number => throw new Exception());

            // Act
            // Assert
            Assert.DoesNotThrow(() => command.ExecuteAsync(0).Wait());
            Assert.That(command.CanExecute(0), Is.False);
            Assert.That(executionInvoked, Is.False);
        }
    }
}
