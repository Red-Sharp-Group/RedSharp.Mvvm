using System;
using System.Diagnostics;
using System.Text;
using RedSharp.Mvvm.Abstracts;
using RedSharp.Mvvm.Bindings.Entities;
using RedSharp.Mvvm.Bindings.Helpers;
using RedSharp.Mvvm.Components.Utils;

namespace RedSharp.Mvvm.Bindings.Tests.Helpers
{
    public class BindingBuilderHelperTests
    {
        private class BaseClass : ObservableObject
        {
            private string _name;

            public string Name
            {
                get => _name;
                set => CompareAndSetValue(ref _name, value);
            }
        }

        private class TestClass : BaseClass
        {
            private int _intValue;
            private int _privateSetValue;
            private TestClass _child;

            public int IntValue
            {
                get => _intValue;
                set => CompareAndSetValue(ref _intValue, value);
            }

            public int PrivateSetValue
            {
                get => _privateSetValue;
                private set => CompareAndSetValue(ref _privateSetValue, value);
            }

            public int Computed => _intValue * 2;

            public TestClass Child
            {
                get => _child;
                set => CompareAndSetValue(ref _child, value);
            }

            public int Method() => _intValue;

            public void SetSilently(int value) => _intValue = value;
        }

        //=======================================================================================================//

        [Test]
        public void Bind_PropertyWithSetter_TwoWay()
        {
            // Arrange
            var obj = new TestClass();
            var expression = obj.Bind(x => x.IntValue).CompleteExpression();

            // Act
            expression.Value = 5;

            // Assert
            Assert.That(expression.IsReadOnly, Is.False);
            Assert.That(obj.IntValue, Is.EqualTo(5));
            Assert.That(expression.Value, Is.EqualTo(5));
        }

        [Test]
        public void Bind_PrivateSetter_TwoWay()
        {
            // Arrange
            var obj = new TestClass();
            var expression = obj.Bind(x => x.PrivateSetValue).CompleteExpression();

            // Act
            expression.Value = 7;

            // Assert
            Assert.That(obj.PrivateSetValue, Is.EqualTo(7));
        }

        [Test]
        public void Bind_GetterOnly_ReadOnly()
        {
            // Arrange
            var obj = new TestClass();

            // Act
            var expression = obj.Bind(x => x.Computed).CompleteExpression();

            // Assert
            Assert.That(expression.IsReadOnly, Is.True);
            Assert.That(() => expression.Value = 1, Throws.TypeOf<NotSupportedException>());
        }

        [Test]
        public void Bind_ReadOnlyFlag_WritingForbidden()
        {
            // Arrange
            var obj = new TestClass { IntValue = 3 };

            // Act
            var expression = obj.Bind(x => x.IntValue, readOnly: true).CompleteExpression();

            obj.IntValue = 4;

            // Assert
            Assert.That(expression.IsReadOnly, Is.True);
            Assert.That(expression.Value, Is.EqualTo(4));
            Assert.That(() => expression.Value = 1, Throws.TypeOf<NotSupportedException>());
        }

        [Test]
        public void Bind_BaseClassProperty_Works()
        {
            // Arrange
            var obj = new TestClass();
            var expression = obj.Bind(x => x.Name).CompleteExpression();

            // Act
            obj.Name = "changed";
            var read = expression.Value;

            expression.Value = "written";

            // Assert
            Assert.That(read, Is.EqualTo("changed"));
            Assert.That(obj.Name, Is.EqualTo("written"));
        }

        [Test]
        public void Bind_ConvertedValue_ThrowsWithTypes()
        {
            // Arrange
            var obj = new TestClass();

            // Act, Assert
            Assert.That(() => obj.Bind<TestClass, object>(x => x.IntValue),
                        Throws.ArgumentException.With.Message.Contains(typeof(int).ToString()).And.Message.Contains(typeof(object).ToString()));

            Assert.That(() => obj.Bind<TestClass, long>(x => x.IntValue), Throws.ArgumentException);
        }

        [Test]
        public void Bind_Chain_UpdatedOnChildChange()
        {
            // Arrange
            var obj = new TestClass { Child = new TestClass { IntValue = 1 } };
            var expression = obj.Bind(x => x.Child).Bind(x => x.IntValue).CompleteExpression();

            // Act
            obj.Child.IntValue = 2;
            var afterValue = expression.Value;

            obj.Child = new TestClass { IntValue = 3 };

            // Assert
            Assert.That(afterValue, Is.EqualTo(2));
            Assert.That(expression.Value, Is.EqualTo(3));
        }

        [Test]
        public void Bind_Accessor_TwoWay()
        {
            // Arrange
            var obj = new TestClass();
            var accessor = new PropertyAccessor<TestClass, int>(nameof(TestClass.IntValue), x => x.IntValue, (x, value) => x.IntValue = value);
            var expression = obj.Bind(accessor).CompleteExpression();

            // Act
            obj.IntValue = 2;
            var read = expression.Value;

            expression.Value = 5;

            // Assert
            Assert.That(read, Is.EqualTo(2));
            Assert.That(obj.IntValue, Is.EqualTo(5));
        }

        [Test]
        public void Bind_BaseClassAccessorInChain_Works()
        {
            // Arrange
            var obj = new TestClass { Child = new TestClass { Name = "first" } };
            var childAccessor = new PropertyAccessor<TestClass, TestClass>(nameof(TestClass.Child), x => x.Child);
            var nameAccessor = new PropertyAccessor<BaseClass, string>(nameof(BaseClass.Name), x => x.Name);

            var expression = obj.Bind(childAccessor).Bind(nameAccessor).CompleteExpression();

            // Act
            obj.Child = new TestClass { Name = "second" };

            // Assert
            Assert.That(expression.Value, Is.EqualTo("second"));
            Assert.That(expression.IsReadOnly, Is.True);
        }

        [Test]
        public void Bind_NullAccessor_Throws()
        {
            // Arrange
            var obj = new TestClass();

            // Act, Assert
            Assert.That(() => obj.Bind((PropertyAccessor<TestClass, int>)null), Throws.ArgumentNullException);
        }

        [Test]
        public void Builder_Branched_EveryBranchWorks()
        {
            // Arrange
            var obj = new TestClass { Child = new TestClass { IntValue = 1 } };
            var prefix = obj.Bind(x => x.Child).Bind(x => x.IntValue);

            var plus = prefix.Convert(value => value + 100).CompleteExpression();
            var text = prefix.Convert(value => "#" + value).CompleteExpression();
            var plain = prefix.CompleteExpression();

            // Act
            obj.Child.IntValue = 2;
            var afterValueChange = (plus.Value, text.Value, plain.Value);

            obj.Child = new TestClass { IntValue = 3 };

            // Assert
            Assert.That(afterValueChange, Is.EqualTo((102, "#2", 2)));
            Assert.That((plus.Value, text.Value, plain.Value), Is.EqualTo((103, "#3", 3)));
        }

        [Test]
        public void Builder_CompletedTwice_IndependentExpressions()
        {
            // Arrange
            var first = new TestClass { Child = new TestClass { IntValue = 1 } };
            var builder = first.Bind(x => x.Child).Bind(x => x.IntValue);

            var expression1 = builder.CompleteExpression();
            var expression2 = builder.CompleteExpression();

            // Act
            first.Child = new TestClass { IntValue = 5 };

            // Assert: with shared chains the second expression would not be updated
            Assert.That(expression1.Value, Is.EqualTo(5));
            Assert.That(expression2.Value, Is.EqualTo(5));
        }

        [Test]
        public void Builder_Default_ThrowsOnUse()
        {
            // Arrange
            var builder = default(BindingBuilderHelper.BindingBuilder<TestClass>);

            // Act, Assert
            Assert.That(() => builder.Bind(x => x.IntValue), Throws.ArgumentException);
            Assert.That(() => builder.Convert(x => x), Throws.ArgumentException);
            Assert.That(() => builder.CompleteExpression(), Throws.ArgumentException);
        }

        [Test]
        public void CompleteExpression_ConverterReturnsDefault_NextChainsCalculated()
        {
            // Arrange
            var obj = new TestClass { IntValue = 0 };

            // Act: the first converter returns false, the default value of bool
            var expression = obj.Bind(x => x.IntValue)
                                .Convert(value => value > 0)
                                .Convert(value => value ? "has" : "empty")
                                .CompleteExpression();

            var initial = expression.Value;

            obj.IntValue = 1;

            // Assert
            Assert.That(initial, Is.EqualTo("empty"));
            Assert.That(expression.Value, Is.EqualTo("has"));
        }

        [Test]
        public void CompleteExpression_MissingTarget_NextChainsCalculated()
        {
            // Arrange
            var obj = new TestClass();

            // Act: no child, so the target of the name chain is null before and after the update
            var expression = obj.Bind(x => x.Child)
                                .Bind(x => x.Name)
                                .Convert(value => value ?? "none")
                                .CompleteExpression();

            var initial = expression.Value;

            obj.Child = new TestClass { Name = "child" };

            // Assert
            Assert.That(initial, Is.EqualTo("none"));
            Assert.That(expression.Value, Is.EqualTo("child"));
        }

        [Test]
        public void ForceUpdate_ChangedWithoutNotification_Reread()
        {
            // Arrange
            var obj = new TestClass { Child = new TestClass { IntValue = 1 } };
            var expression = (BindingExpression<int>)obj.Bind(x => x.Child).Bind(x => x.IntValue).CompleteExpression();
            var notified = false;

            obj.Child.SetSilently(5);

            expression.PropertyChanged += (sender, arguments) => notified = true;

            // Act
            expression.ForceUpdate();

            // Assert
            Assert.That(expression.Value, Is.EqualTo(5));
            Assert.That(notified, Is.True);
        }

        private class CollectingTraceListener : TraceListener
        {
            public StringBuilder Output { get; } = new StringBuilder();

            public override void Write(string message) => Output.Append(message);

            public override void WriteLine(string message) => Output.AppendLine(message);
        }

        private static int ThrowingConverter(int value)
        {
            if (value < 0)
                throw new InvalidOperationException("negative value");

            return value * 10;
        }

        [Test]
        public void Update_ConverterThrows_TracedAndLastValueKept()
        {
            // Arrange
            var obj = new TestClass { IntValue = 1 };
            var expression = obj.Bind(x => x.IntValue).Convert(ThrowingConverter).CompleteExpression();
            var listener = new CollectingTraceListener();
            var notified = false;

            expression.PropertyChanged += (sender, arguments) => notified = true;

            Trace.Listeners.Add(listener);

            // Act
            try
            {
                obj.IntValue = -1;
            }
            finally
            {
                Trace.Listeners.Remove(listener);
            }

            // Assert
            Assert.That(expression.Value, Is.EqualTo(10));
            Assert.That(notified, Is.False);
            Assert.That(listener.Output.ToString(), Does.Contain("negative value"));
        }

        [Test]
        public void Update_AfterConverterThrows_Recovers()
        {
            // Arrange
            var obj = new TestClass { IntValue = 1 };
            var expression = obj.Bind(x => x.IntValue).Convert(ThrowingConverter).CompleteExpression();

            obj.IntValue = -1;

            // Act
            obj.IntValue = 2;

            // Assert
            Assert.That(expression.Value, Is.EqualTo(20));
        }

        [Test]
        public void CompleteExpression_ConverterThrowsInitially_DoesNotThrow()
        {
            // Arrange
            var obj = new TestClass { IntValue = -1 };

            // Act
            var expression = obj.Bind(x => x.IntValue).Convert(ThrowingConverter).CompleteExpression();

            obj.IntValue = 3;

            // Assert
            Assert.That(expression.Value, Is.EqualTo(30));
        }

        [Test]
        public void Bind_NestedAccess_Throws()
        {
            // Arrange
            var obj = new TestClass { Child = new TestClass() };

            // Act, Assert
            Assert.That(() => obj.Bind(x => x.Child.IntValue), Throws.ArgumentException);
        }

        [Test]
        public void Bind_MethodCall_Throws()
        {
            // Arrange
            var obj = new TestClass();

            // Act, Assert
            Assert.That(() => obj.Bind(x => x.Method()), Throws.ArgumentException);
        }
    }
}
