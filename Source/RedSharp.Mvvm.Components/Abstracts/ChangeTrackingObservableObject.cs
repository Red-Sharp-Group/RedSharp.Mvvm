using System;
using System.ComponentModel;

namespace RedSharp.Mvvm.Components.Abstracts
{
    /// <summary>
    /// <see cref="CompositeObservableObject"/> with <see cref="ChangeTrackingComponent"/>.
    /// </summary>
    /// <remarks>
    /// The tracked properties are registered in the global cache of <see cref="ChangeTrackingComponent"/>,
    /// the static methods of this class are shortcuts for its registration methods.
    /// </remarks>
    public abstract class ChangeTrackingObservableObject : CompositeObservableObject, IChangeTracking
    {
        private ChangeTrackingComponent _trackingComponent;

        public ChangeTrackingObservableObject()
        {
            _trackingComponent = new ChangeTrackingComponent(this);

            AttachInternalComponent(_trackingComponent);
        }

        public bool IsChanged => _trackingComponent.IsChanged;

        public void AcceptChanges() => _trackingComponent.AcceptChanges();


        /// <inheritdoc cref="ChangeTrackingComponent.RegisterAllProperties(Type)"/>
        protected static void TrackAllProperties<TType>() => ChangeTrackingComponent.RegisterAllProperties<TType>();

        /// <inheritdoc cref="ChangeTrackingComponent.RegisterAllProperties(Type)"/>
        protected static void TrackAllProperties(Type type) => ChangeTrackingComponent.RegisterAllProperties(type);

        /// <inheritdoc cref="ChangeTrackingComponent.RegisterProperties(Type, string[])"/>
        protected static void TrackProperties<TType>(params string[] properties) => ChangeTrackingComponent.RegisterProperties<TType>(properties);

        /// <inheritdoc cref="ChangeTrackingComponent.RegisterProperties(Type, string[])"/>
        protected static void TrackProperties(Type type, params string[] properties) => ChangeTrackingComponent.RegisterProperties(type, properties);
    }
}
