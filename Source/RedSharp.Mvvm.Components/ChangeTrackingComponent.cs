using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Abstracts;
using RedSharp.Mvvm.Components.Interfaces;
using RedSharp.Mvvm.Components.Utils;

namespace RedSharp.Mvvm.Components
{
    public class ChangeTrackingComponent : ObservableObject, IChangeTracking, IObservableComponent
    {
        /// <summary>
        /// The registrations of all types, used by <see cref="ChangeTrackingComponent(object)"/>.
        /// </summary>
        private static readonly TypeRelatedCache<string> _globalCache = CreateCache();

        private ISet<string> _targetProperties;
        private bool _isChanged;

        /// <summary>
        /// Tracks the properties registered for the type of the owner and its base types in the global cache.
        /// </summary>
        /// <remarks>
        /// The registrations are made by <see cref="RegisterProperties(Type, string[])"/> and <see cref="RegisterAllProperties(Type)"/>,
        /// usually in the static constructor of the owner. The registrations made after the creation do not affect the component.
        /// <br/>No registrations are allowed, then nothing is tracked.
        /// </remarks>
        /// <param name="owner">The owner, only its actual type (<see cref="object.GetType"/>) is used.</param>
        /// <exception cref="ArgumentNullException"><paramref name="owner"/> is null.</exception>
        public ChangeTrackingComponent(object owner) : this(owner, _globalCache)
        { }

        /// <summary>
        /// Tracks the properties registered for the type of the owner and its base types in the given cache.
        /// </summary>
        /// <remarks>
        /// An own cache isolates the registrations from the global ones, f.e. for tests or for different configurations.
        /// Create it by <see cref="CreateCache"/>, fill it by <see cref="RegisterProperties(TypeRelatedCache{string}, Type, string[])"/>
        /// and <see cref="RegisterAllProperties(TypeRelatedCache{string}, Type)"/>.
        /// </remarks>
        /// <param name="owner">The owner, only its actual type (<see cref="object.GetType"/>) is used.</param>
        /// <param name="cache">The registrations.</param>
        /// <exception cref="ArgumentNullException"><paramref name="owner"/> or <paramref name="cache"/> is null.</exception>
        public ChangeTrackingComponent(object owner, TypeRelatedCache<string> cache)
        {
            ArgumentsGuard.ThrowIfNull(owner, nameof(owner));
            ArgumentsGuard.ThrowIfNull(cache, nameof(cache));

            _targetProperties = cache.GetParametersForType(owner.GetType());
        }

        /// <summary>
        /// Tracks the given properties.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="targetProperties"/> is null.</exception>
        public ChangeTrackingComponent(ISet<string> targetProperties)
        {
            ArgumentsGuard.ThrowIfNull(targetProperties, nameof(targetProperties));

            _targetProperties = targetProperties;
        }

        public bool IsChanged
        {
            get => _isChanged;
            private set
            {
                if (_isChanged == value)
                    return;

                RaisePropertyChanging();

                _isChanged = value;

                RaisePropertyChanged();
            }
        }

        public void AcceptChanges()
        {
            IsChanged = false;
        }

        public void ReportChange([CallerMemberName] string propertyName = null)
        {
            if (!IsChanged && _targetProperties.Contains(propertyName))
                IsChanged = true;
        }

        void IObservableComponent.OwnerPropertyChanging<TValue>(TValue value, string propertyName)
        { }

        void IObservableComponent.OwnerPropertyChanged<TValue>(TValue value, string propertyName) => ReportChange(propertyName);

        /// <summary>
        /// Creates an own cache of the registrations, see <see cref="ChangeTrackingComponent(object, TypeRelatedCache{string})"/>.
        /// </summary>
        /// <remarks>
        /// The names are compared case-sensitive.
        /// </remarks>
        public static TypeRelatedCache<string> CreateCache()
        {
            return new TypeRelatedCache<string>(StringComparer.Ordinal);
        }

        /// <inheritdoc cref="RegisterAllProperties(TypeRelatedCache{string}, Type)"/>
        public static void RegisterAllProperties<TType>() => RegisterAllProperties(_globalCache, typeof(TType));

        /// <inheritdoc cref="RegisterAllProperties(TypeRelatedCache{string}, Type)"/>
        public static void RegisterAllProperties(Type type) => RegisterAllProperties(_globalCache, type);

        /// <summary>
        /// Registers all instance properties declared by the type itself for the tracking, including non-public ones.
        /// </summary>
        /// <remarks>
        /// The properties of the base types are not included, they are registered for the base types.
        /// <br/>Expected to be invoked from the static constructor of the type, before the creation of the instances.
        /// <br/>A type without properties registers nothing.
        /// <br/>The overloads without a cache register in the global cache.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="cache"/> or <paramref name="type"/> is null.</exception>
        public static void RegisterAllProperties(TypeRelatedCache<string> cache, Type type)
        {
            ArgumentsGuard.ThrowIfNull(cache, nameof(cache));
            ArgumentsGuard.ThrowIfNull(type, nameof(type));

            var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

            if (properties.Length == 0)
                return;

            var names = new string[properties.Length];

            for (int i = 0; i < properties.Length; i++)
                names[i] = properties[i].Name;

            cache.RegisterParameters(type, names);
        }

        /// <inheritdoc cref="RegisterProperties(TypeRelatedCache{string}, Type, string[])"/>
        public static void RegisterProperties<TType>(params string[] properties) => RegisterProperties(_globalCache, typeof(TType), properties);

        /// <inheritdoc cref="RegisterProperties(TypeRelatedCache{string}, Type, string[])"/>
        public static void RegisterProperties(Type type, params string[] properties) => RegisterProperties(_globalCache, type, properties);

        /// <summary>
        /// Registers the named properties of the type for the tracking.
        /// </summary>
        /// <remarks>
        /// The names are not validated: the tracking only compares the names of the raised notifications.
        /// <br/>Expected to be invoked from the static constructor of the type, before the creation of the instances.
        /// <br/>The overloads without a cache register in the global cache.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="cache"/>, <paramref name="type"/> or <paramref name="properties"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="properties"/> is empty.</exception>
        public static void RegisterProperties(TypeRelatedCache<string> cache, Type type, params string[] properties)
        {
            ArgumentsGuard.ThrowIfNull(cache, nameof(cache));

            cache.RegisterParameters(type, properties);
        }
    }
}
