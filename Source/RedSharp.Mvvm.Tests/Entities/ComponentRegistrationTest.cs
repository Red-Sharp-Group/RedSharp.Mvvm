using System;
using RedSharp.Mvvm.Components;
using RedSharp.Mvvm.Components.Abstracts;

namespace RedSharp.Mvvm.Tests.Entities
{
    public class ComponentRegistrationTest
    {
        /// <summary>
        /// Both components on one object, registered by the components themselves.
        /// </summary>
        private class Combined : CompositeObservableObject
        {
            private int _value;

            static Combined()
            {
                ChangeTrackingComponent.RegisterProperties<Combined>(nameof(Value));
                EditableObjectComponent.RegisterProperties<Combined>(nameof(Value));
            }

            public Combined()
            {
                Tracking = new ChangeTrackingComponent(this);
                Editing = new EditableObjectComponent(this);

                AttachInternalComponent(Tracking);
                AttachInternalComponent(Editing);
            }

            public ChangeTrackingComponent Tracking { get; }

            public EditableObjectComponent Editing { get; }

            public int Value
            {
                get => _value;
                set => CompareAndSetValue(ref _value, value);
            }
        }

        /// <summary>
        /// The editable component does not need to be attached: it reads and writes the owner by accessors.
        /// </summary>
        private class Isolated : CompositeObservableObject
        {
            private int _value;

            public int Value
            {
                get => _value;
                set => CompareAndSetValue(ref _value, value);
            }
        }

        /// <summary>
        /// <see cref="Second"/> throws while <see cref="Fail"/> is set, f.e. a validation.
        /// </summary>
        private class Failing : CompositeObservableObject
        {
            private int _first;
            private int _second;
            private int _third;

            static Failing() => EditableObjectComponent.RegisterProperties<Failing>(nameof(First), nameof(Second), nameof(Third));

            public bool Fail;

            public int First
            {
                get => _first;
                set => CompareAndSetValue(ref _first, value);
            }

            public int Second
            {
                get => _second;
                set
                {
                    if (Fail)
                        throw new InvalidOperationException("validation");

                    CompareAndSetValue(ref _second, value);
                }
            }

            public int Third
            {
                get => _third;
                set => CompareAndSetValue(ref _third, value);
            }

            public void AttachNull() => AttachInternalComponent(null);
        }

        //=======================================================================================================//

        [Test]
        public void CancelEdit_SetterThrows_OthersRestoredAndCanBeRepeated()
        {
            // Arrange
            var obj = new Failing { First = 1, Second = 2, Third = 3 };
            var editing = new EditableObjectComponent(obj);

            editing.BeginEdit();

            obj.First = 10;
            obj.Second = 20;
            obj.Third = 30;
            obj.Fail = true;

            // Act
            Assert.That(editing.CancelEdit, Throws.InvalidOperationException);

            var afterFailure = (obj.First, obj.Second, obj.Third, editing.IsBeingEdited);

            obj.Fail = false;

            editing.CancelEdit();

            // Assert
            Assert.That(afterFailure, Is.EqualTo((1, 20, 3, true)));
            Assert.That((obj.First, obj.Second, obj.Third), Is.EqualTo((1, 2, 3)));
            Assert.That(editing.IsBeingEdited, Is.False);
        }

        [Test]
        public void AttachInternalComponent_Null_ThrowsAndObjectStillWorks()
        {
            // Arrange
            var obj = new Failing();

            // Act
            Assert.That(obj.AttachNull, Throws.ArgumentNullException);

            obj.First = 5;

            // Assert
            Assert.That(obj.First, Is.EqualTo(5));
        }

        [Test]
        public void Combined_ChangeAndCancel_TrackedAndRestored()
        {
            // Arrange
            var obj = new Combined { Value = 1 };

            obj.Tracking.AcceptChanges();

            // Act
            obj.Editing.BeginEdit();
            obj.Value = 2;

            var changedWhileEditing = obj.Tracking.IsChanged;

            obj.Editing.CancelEdit();

            // Assert
            Assert.That(changedWhileEditing, Is.True);
            Assert.That(obj.Value, Is.EqualTo(1));
        }

        [Test]
        public void OwnCache_RegistrationsIsolatedFromGlobal()
        {
            // Arrange
            var cache = EditableObjectComponent.CreateCache();

            EditableObjectComponent.RegisterProperties(cache, typeof(Isolated), nameof(Isolated.Value));

            var obj = new Isolated { Value = 1 };
            var global = new Isolated { Value = 1 };

            var objEditing = new EditableObjectComponent(obj, cache);
            var globalEditing = new EditableObjectComponent(global);

            // Act
            objEditing.BeginEdit();
            globalEditing.BeginEdit();

            obj.Value = 2;
            global.Value = 2;

            objEditing.CancelEdit();
            globalEditing.CancelEdit();

            // Assert
            Assert.That(obj.Value, Is.EqualTo(1));
            Assert.That(global.Value, Is.EqualTo(2));
        }
    }
}
