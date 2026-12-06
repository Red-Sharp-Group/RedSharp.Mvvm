using System;
using System.ComponentModel;

namespace RedSharp.Mvvm.Components.Abstracts
{
    /// <summary>
    /// <see cref="CompositeObservableObject"/> with <see cref="EditableObjectComponent"/>.
    /// </summary>
    /// <remarks>
    /// The backed up properties are registered in the global cache of <see cref="EditableObjectComponent"/>,
    /// the static methods of this class are shortcuts for its registration methods.
    /// </remarks>
    public abstract class EditableObservableObject : CompositeObservableObject, IEditableObject
    {
        private EditableObjectComponent _editableObjectComponent;

        public EditableObservableObject()
        {
            _editableObjectComponent = new EditableObjectComponent(this);

            AttachInternalComponent(_editableObjectComponent);
        }

        public bool IsBeingEdited => _editableObjectComponent.IsBeingEdited;

        public void BeginEdit() => _editableObjectComponent.BeginEdit();

        public void CancelEdit() => _editableObjectComponent.CancelEdit();

        public void EndEdit() => _editableObjectComponent.EndEdit();


        /// <inheritdoc cref="EditableObjectComponent.RegisterAllProperties(Type)"/>
        protected static void BackupAllProperties<TType>() => EditableObjectComponent.RegisterAllProperties<TType>();

        /// <inheritdoc cref="EditableObjectComponent.RegisterAllProperties(Type)"/>
        protected static void BackupAllProperties(Type type) => EditableObjectComponent.RegisterAllProperties(type);

        /// <inheritdoc cref="EditableObjectComponent.RegisterProperties(Type, string[])"/>
        protected static void BackupProperties<TType>(params string[] properties) => EditableObjectComponent.RegisterProperties<TType>(properties);

        /// <inheritdoc cref="EditableObjectComponent.RegisterProperties(Type, string[])"/>
        protected static void BackupProperties(Type type, params string[] properties) => EditableObjectComponent.RegisterProperties(type, properties);
    }
}
