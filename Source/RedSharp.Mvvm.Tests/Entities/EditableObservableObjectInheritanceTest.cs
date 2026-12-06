using RedSharp.Mvvm.Components.Abstracts;

namespace RedSharp.Mvvm.Tests.Entities
{
    public class EditableObservableObjectInheritanceTest
    {
        private class NothingRegistered : EditableObservableObject
        {
            public int Value { get; set; }
        }

        private class EditableBase : EditableObservableObject
        {
            private int _baseValue;

            static EditableBase() => BackupAllProperties<EditableBase>();

            public int BaseValue
            {
                get => _baseValue;
                set => CompareAndSetValue(ref _baseValue, value);
            }
        }

        /// <summary>
        /// Registers the base property again, by name and with all properties.
        /// </summary>
        private class EditableDerived : EditableBase
        {
            private int _derivedValue;

            static EditableDerived()
            {
                BackupProperties<EditableDerived>(nameof(BaseValue));
                BackupAllProperties<EditableDerived>();
            }

            public int DerivedValue
            {
                get => _derivedValue;
                set => CompareAndSetValue(ref _derivedValue, value);
            }
        }

        private class Counting : EditableObservableObject
        {
            private int _value;

            static Counting()
            {
                BackupAllProperties<Counting>();
                BackupAllProperties<Counting>();
            }

            public int SetCount;

            public int Value
            {
                get => _value;
                set
                {
                    SetCount++;
                    _value = value;
                }
            }
        }

        private class WithTypo : EditableObservableObject
        {
            public static void Register() => BackupProperties<WithTypo>("Vlaue");

            public int Value { get; set; }
        }

        //=======================================================================================================//

        [Test]
        public void Constructor_NothingRegistered_EditingDoesNothing()
        {
            // Arrange
            var obj = new NothingRegistered();

            // Act
            obj.BeginEdit();
            obj.Value = 5;
            obj.CancelEdit();

            // Assert
            Assert.That(obj.Value, Is.EqualTo(5));
        }

        [Test]
        public void CancelEdit_BaseAndDerivedProperties_Restored()
        {
            // Arrange
            var obj = new EditableDerived { BaseValue = 1, DerivedValue = 2 };

            // Act
            obj.BeginEdit();
            obj.BaseValue = 10;
            obj.DerivedValue = 20;
            obj.CancelEdit();

            // Assert
            Assert.That(obj.BaseValue, Is.EqualTo(1));
            Assert.That(obj.DerivedValue, Is.EqualTo(2));
        }

        [Test]
        public void CancelEdit_RegisteredTwice_RestoredOnce()
        {
            // Arrange
            var obj = new Counting();

            obj.BeginEdit();
            obj.Value = 1;

            // Act
            obj.CancelEdit();

            // Assert: one set by the test, one by the restore
            Assert.That(obj.Value, Is.EqualTo(0));
            Assert.That(obj.SetCount, Is.EqualTo(2));
        }

        [Test]
        public void BackupProperties_Typo_Throws()
        {
            // Act, Assert
            Assert.That(WithTypo.Register, Throws.ArgumentException);
        }
    }
}
