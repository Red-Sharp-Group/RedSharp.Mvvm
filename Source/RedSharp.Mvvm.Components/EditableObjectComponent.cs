using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.ExceptionServices;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Abstracts;
using RedSharp.Mvvm.Components.Helpers;
using RedSharp.Mvvm.Components.Interfaces;
using RedSharp.Mvvm.Components.Utils;

namespace RedSharp.Mvvm.Components
{
    public class EditableObjectComponent : ObservableObject, IEditableObject, IObservableComponent
    {
        private struct PropertyCache
        {
            public IPropertyAccessor Property;
            public object Value;
        }

        /// <summary>
        /// The registrations of all types, used by <see cref="EditableObjectComponent(ObservableObject)"/>.
        /// </summary>
        private static readonly TypeRelatedCache<IPropertyAccessor> _globalCache = CreateCache();

        private bool _isBeingEdited;
        private ObservableObject _owner;
        private List<PropertyCache> _cache;

        /// <summary>
        /// Backs up the properties registered for the type of the owner and its base types in the global cache.
        /// </summary>
        /// <remarks>
        /// The registrations are made by <see cref="RegisterProperties(Type, string[])"/> and <see cref="RegisterAllProperties(Type)"/>,
        /// usually in the static constructor of the owner. The registrations made after the creation do not affect the component.
        /// <br/>No registrations are allowed, then the editing does nothing.
        /// </remarks>
        /// <param name="owner">The owner, its actual type (<see cref="object.GetType"/>) is used.</param>
        /// <exception cref="ArgumentNullException"><paramref name="owner"/> is null.</exception>
        public EditableObjectComponent(ObservableObject owner) : this(owner, _globalCache)
        { }

        /// <summary>
        /// Backs up the properties registered for the type of the owner and its base types in the given cache.
        /// </summary>
        /// <remarks>
        /// An own cache isolates the registrations from the global ones, f.e. for tests or for different configurations.
        /// Create it by <see cref="CreateCache"/>, fill it by <see cref="RegisterProperties(TypeRelatedCache{IPropertyAccessor}, Type, string[])"/>
        /// and <see cref="RegisterAllProperties(TypeRelatedCache{IPropertyAccessor}, Type)"/>.
        /// </remarks>
        /// <param name="owner">The owner, its actual type (<see cref="object.GetType"/>) is used.</param>
        /// <param name="cache">The registrations.</param>
        /// <exception cref="ArgumentNullException"><paramref name="owner"/> or <paramref name="cache"/> is null.</exception>
        public EditableObjectComponent(ObservableObject owner, TypeRelatedCache<IPropertyAccessor> cache)
        {
            ArgumentsGuard.ThrowIfNull(owner, nameof(owner));
            ArgumentsGuard.ThrowIfNull(cache, nameof(cache));

            _owner = owner;

            InitializeCache(cache.GetParametersForType(owner.GetType()));
        }

        /// <summary>
        /// Backs up the named properties of the owner, including the ones declared by its base types.
        /// </summary>
        /// <remarks>
        /// The accessors are created by reflection on every call, prefer the other constructor with cached accessors.
        /// <br/>An empty set is allowed, then the editing does nothing.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="owner"/> or <paramref name="targetProperties"/> is null.</exception>
        /// <exception cref="ArgumentException">A property is not found or is not compatible, see <see cref="PropertyAccessorHelper.CreateAccessors(System.Type, IEnumerable{string}, bool)"/>.</exception>
        public EditableObjectComponent(ObservableObject owner, ISet<string> targetProperties)
        {
            ArgumentsGuard.ThrowIfNull(owner, nameof(owner));
            ArgumentsGuard.ThrowIfNull(targetProperties, nameof(targetProperties));

            _owner = owner;

            InitializeCache(PropertyAccessorHelper.CreateAccessors(_owner.GetType(), targetProperties, includeBase: true));
        }

        /// <summary>
        /// Backs up the properties of the owner by the given accessors.
        /// </summary>
        /// <remarks>
        /// An empty set is allowed, then the editing does nothing.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="owner"/> or <paramref name="targetProperties"/> is null.</exception>
        public EditableObjectComponent(ObservableObject owner, ISet<IPropertyAccessor> targetProperties)
        {
            ArgumentsGuard.ThrowIfNull(owner, nameof(owner));
            ArgumentsGuard.ThrowIfNull(targetProperties, nameof(targetProperties));

            _owner = owner;

            InitializeCache(targetProperties);
        }

        public bool IsBeingEdited
        {
            get => _isBeingEdited;
            private set
            {
                if (_isBeingEdited == value)
                    return;

                RaisePropertyChanging();

                _isBeingEdited = value;

                RaisePropertyChanged();
            }
        }

        public void BeginEdit()
        {
            if (IsBeingEdited)
                return;

            for (int i = 0; i < _cache.Count; i++)
            {
                var property = _cache[i].Property;
                var value = property.Get(_owner);

                _cache[i] = new PropertyCache()
                {
                    Property = property,
                    Value = value
                };
            }

            IsBeingEdited = true;
        }

        /// <summary>
        /// Restores the values backed up by <see cref="BeginEdit"/>.
        /// </summary>
        /// <remarks>
        /// If a setter throws, the other properties are still restored, then the exception is rethrown
        /// (<see cref="AggregateException"/> if several setters threw). The editing stays active and the backup is kept,
        /// so the cancellation can be repeated, or the editing can be ended by <see cref="EndEdit"/>.
        /// </remarks>
        public void CancelEdit()
        {
            if (!IsBeingEdited)
                return;

            var exceptions = default(List<Exception>);

            // the backup is cleared only after all properties are restored: a failed cancellation can be repeated
            for (int i = 0; i < _cache.Count; i++)
            {
                try
                {
                    _cache[i].Property.Set(_owner, _cache[i].Value);
                }
                catch (Exception exception)
                {
                    if (exceptions == null)
                        exceptions = new List<Exception>();

                    exceptions.Add(exception);
                }
            }

            if (exceptions != null)
            {
                if (exceptions.Count == 1)
                    ExceptionDispatchInfo.Capture(exceptions[0]).Throw();

                throw new AggregateException(exceptions);
            }

            ClearBackup();

            IsBeingEdited = false;
        }

        public void EndEdit()
        {
            if (!IsBeingEdited)
                return;

            ClearBackup();

            IsBeingEdited = false;
        }

        /// <summary>
        /// Drops the backed up values, so they do not hold the objects.
        /// </summary>
        private void ClearBackup()
        {
            for (int i = 0; i < _cache.Count; i++)
            {
                _cache[i] = new PropertyCache()
                {
                    Property = _cache[i].Property,
                    Value = null
                };
            }
        }

        void IObservableComponent.OwnerPropertyChanging<TValue>(TValue value, string propertyName)
        { }

        void IObservableComponent.OwnerPropertyChanged<TValue>(TValue value, string propertyName)
        { }

        /// <summary>
        /// Creates an own cache of the registrations, see <see cref="EditableObjectComponent(ObservableObject, TypeRelatedCache{IPropertyAccessor})"/>.
        /// </summary>
        /// <remarks>
        /// The accessors are compared by the name: the accessor of the most derived type wins,
        /// repeated registrations of a property do not create duplicates.
        /// </remarks>
        public static TypeRelatedCache<IPropertyAccessor> CreateCache()
        {
            return new TypeRelatedCache<IPropertyAccessor>(PropertyAccessorNameComparer.Instance);
        }

        /// <inheritdoc cref="RegisterAllProperties(TypeRelatedCache{IPropertyAccessor}, Type)"/>
        public static void RegisterAllProperties<TType>() => RegisterAllProperties(_globalCache, typeof(TType));

        /// <inheritdoc cref="RegisterAllProperties(TypeRelatedCache{IPropertyAccessor}, Type)"/>
        public static void RegisterAllProperties(Type type) => RegisterAllProperties(_globalCache, type);

        /// <summary>
        /// Registers all compatible properties of the type and its base types for the backup,
        /// see <see cref="PropertyAccessorHelper.GetCompatibleProperties"/>.
        /// </summary>
        /// <remarks>
        /// Expected to be invoked from the static constructor of the type, before the creation of the instances.
        /// <br/>A type without compatible properties registers nothing.
        /// <br/>The overloads without a cache register in the global cache.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="cache"/> or <paramref name="type"/> is null.</exception>
        public static void RegisterAllProperties(TypeRelatedCache<IPropertyAccessor> cache, Type type)
        {
            ArgumentsGuard.ThrowIfNull(cache, nameof(cache));

            var accessors = PropertyAccessorHelper.CreateAccessors(type, includeBase: true);

            if (accessors.Count > 0)
                cache.RegisterParameters(type, accessors.ToArray());
        }

        /// <inheritdoc cref="RegisterProperties(TypeRelatedCache{IPropertyAccessor}, Type, string[])"/>
        public static void RegisterProperties<TType>(params string[] properties) => RegisterProperties(_globalCache, typeof(TType), properties);

        /// <inheritdoc cref="RegisterProperties(TypeRelatedCache{IPropertyAccessor}, Type, string[])"/>
        public static void RegisterProperties(Type type, params string[] properties) => RegisterProperties(_globalCache, type, properties);

        /// <summary>
        /// Registers the named properties of the type for the backup, the properties of the base types can be named too.
        /// </summary>
        /// <remarks>
        /// Expected to be invoked from the static constructor of the type, before the creation of the instances.
        /// <br/>The names are case-sensitive, use <c>nameof</c>.
        /// <br/>The overloads without a cache register in the global cache.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="cache"/>, <paramref name="type"/> or <paramref name="properties"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="properties"/> is empty, or a property is not found or is not compatible,
        /// see <see cref="PropertyAccessorHelper.CreateAccessors(Type, IEnumerable{string}, bool)"/>.
        /// </exception>
        public static void RegisterProperties(TypeRelatedCache<IPropertyAccessor> cache, Type type, params string[] properties)
        {
            ArgumentsGuard.ThrowIfNull(cache, nameof(cache));
            ArgumentsGuard.ThrowIfNullOrEmpty(properties, nameof(properties));

            var accessors = PropertyAccessorHelper.CreateAccessors(type, properties, includeBase: true);

            cache.RegisterParameters(type, accessors.ToArray());
        }

        private void InitializeCache(ICollection<IPropertyAccessor> properties)
        {
            _cache = new List<PropertyCache>(properties.Count);

            foreach (var item in properties)
            {
                _cache.Add(new PropertyCache()
                {
                    Property = item,
                    Value = null
                });
            }
        }
    }
}
