using System;
using System.Collections.Generic;
using System.Reflection;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Components.Interfaces;
using RedSharp.Mvvm.Components.Utils;

namespace RedSharp.Mvvm.Components.Helpers
{
    /// <summary>
    /// Creates <see cref="IPropertyAccessor"/> for properties found by reflection.
    /// </summary>
    public static class PropertyAccessorHelper
    {
        /// <summary>
        /// The properties declared by the type itself, including non-public ones.
        /// </summary>
        private const BindingFlags DeclaredPropertiesFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>
        /// Whether an accessor that reads and writes the property can be created.
        /// </summary>
        /// <remarks>
        /// The property has to be readable and writable (non-public accessors are accepted),
        /// non-static, without index parameters and declared by a class.
        /// <br/>Checked by <see cref="PropertyInfo.CanRead"/> and <see cref="PropertyInfo.CanWrite"/>,
        /// so an override that declares only one of the accessors is not compatible,
        /// although <see cref="CreateForPropertyInfo"/> can take the missing accessor from the base property.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="propertyInfo"/> is null.</exception>
        public static bool IsCompatible(PropertyInfo propertyInfo)
        {
            ArgumentsGuard.ThrowIfNull(propertyInfo, nameof(propertyInfo));

            if (!propertyInfo.CanRead || !propertyInfo.CanWrite)
                return false;

            if (propertyInfo.GetMethod.IsStatic)
                return false;

            if (propertyInfo.GetIndexParameters().Length > 0)
                return false;

            // an open instance delegate of a structure requires "ref", and a setter would change a copy
            if (propertyInfo.DeclaringType.IsValueType)
                return false;

            return true;
        }

        /// <summary>
        /// The compatible (see <see cref="IsCompatible"/>) properties of the type.
        /// </summary>
        /// <remarks>
        /// Non-public properties are included.
        /// <br/>With <paramref name="includeBase"/> the base types are walked from the type to <see cref="object"/>,
        /// a name is taken only once: the compatible property of the most derived type wins.
        /// So an override with both accessors replaces the base property, and an override with only a getter
        /// does not hide the base property, its accessor is invoked virtually anyway.
        /// A property hidden with "new" is replaced by the new one, if the new one is compatible.
        /// </remarks>
        /// <param name="type">The type to inspect.</param>
        /// <param name="includeBase">Whether the properties declared by the base types are included.</param>
        /// <returns>The properties, the ones of the most derived type go first.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> is null.</exception>
        public static List<PropertyInfo> GetCompatibleProperties(Type type, bool includeBase = false)
        {
            ArgumentsGuard.ThrowIfNull(type, nameof(type));

            var result = new List<PropertyInfo>();
            var names = new HashSet<string>(StringComparer.Ordinal);

            for (var current = type; current != null; current = current.BaseType)
            {
                foreach (var property in current.GetProperties(DeclaredPropertiesFlags))
                {
                    // the name is taken only by a compatible property, so an incompatible override does not hide the base one
                    if (IsCompatible(property) && names.Add(property.Name))
                        result.Add(property);
                }

                if (!includeBase)
                    break;
            }

            return result;
        }

        /// <summary>
        /// Creates accessors for all compatible properties of the type, see <see cref="GetCompatibleProperties"/>.
        /// </summary>
        /// <param name="type">The type to inspect.</param>
        /// <param name="includeBase">Whether the properties declared by the base types are included.</param>
        /// <returns>The accessors, can be empty.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> is null.</exception>
        public static List<IPropertyAccessor> CreateAccessors(Type type, bool includeBase = false)
        {
            var properties = GetCompatibleProperties(type, includeBase);
            var result = new List<IPropertyAccessor>(properties.Count);

            foreach (var property in properties)
                result.Add(CreateForPropertyInfo(property));

            return result;
        }

        /// <summary>
        /// Creates accessors for the named properties of the type.
        /// </summary>
        /// <remarks>
        /// The names are case-sensitive, repeated names are ignored.
        /// <br/>A name that is not found among the compatible properties (see <see cref="GetCompatibleProperties"/>)
        /// is an error, not skipped: a typo or an unsupported property would silently not be processed otherwise.
        /// </remarks>
        /// <param name="type">The type to inspect.</param>
        /// <param name="names">The names of the properties.</param>
        /// <param name="includeBase">Whether the properties declared by the base types can be named.</param>
        /// <returns>The accessors in the order of the names.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="names"/> is null.</exception>
        /// <exception cref="ArgumentException">A name is null, not found or the property is not compatible.</exception>
        public static List<IPropertyAccessor> CreateAccessors(Type type, IEnumerable<string> names, bool includeBase = false)
        {
            ArgumentsGuard.ThrowIfNull(names, nameof(names));

            var properties = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);

            foreach (var property in GetCompatibleProperties(type, includeBase))
                properties.Add(property.Name, property);

            var result = new List<IPropertyAccessor>();
            var added = new HashSet<string>(StringComparer.Ordinal);

            foreach (var name in names)
            {
                if (name == null)
                    throw new ArgumentException("The names of the properties cannot contain null.", nameof(names));

                if (!properties.TryGetValue(name, out var property))
                    throw new ArgumentException($"The property {type.Name}.{name} is not found or is not compatible: " +
                                                "it has to be readable, writable, non-static and without index parameters.", nameof(names));

                if (added.Add(name))
                    result.Add(CreateForPropertyInfo(property));
            }

            return result;
        }

        /// <summary>
        /// Creates a typed <see cref="PropertyAccessor{TObject, TValue}"/> for the property.
        /// </summary>
        /// <remarks>
        /// The accessors are bound into open instance delegates, the reflection is used only while the accessor is created,
        /// the access itself costs as a delegate call.
        /// <br/>Non-public accessors are used too.
        /// <br/>An override can declare only one of the accessors (f.e. <c>public override int Value => 1;</c>),
        /// then the missing one is taken from the base property. It is invoked virtually, so the most-derived implementation is called.
        /// <br/>Only readable instance properties of classes without parameters are supported:
        /// static properties, indexers, write-only properties and properties of structures are not.
        /// </remarks>
        /// <param name="propertyInfo">The property, <see cref="MemberInfo.DeclaringType"/> becomes the type of the object.</param>
        /// <param name="isReadOnly">
        /// Creates the accessor without the setter even if the property has one,
        /// then <see cref="IPropertyAccessor.IsReadOnly"/> is true and the writing throws <see cref="NotSupportedException"/>.
        /// </param>
        /// <returns>The accessor, its generic arguments are the declaring type and the type of the property.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="propertyInfo"/> is null.</exception>
        /// <exception cref="ArgumentException">The property is not supported.</exception>
        public static IPropertyAccessor CreateForPropertyInfo(PropertyInfo propertyInfo, bool isReadOnly = false)
        {
            ArgumentsGuard.ThrowIfNull(propertyInfo, nameof(propertyInfo));

            var objectType = propertyInfo.DeclaringType;
            var valueType = propertyInfo.PropertyType;

            var getMethod = propertyInfo.GetMethod ?? FindBaseAccessor(propertyInfo.SetMethod, isGetter: true);
            var setMethod = propertyInfo.SetMethod ?? FindBaseAccessor(propertyInfo.GetMethod, isGetter: false);

            if (getMethod == null)
                throw new ArgumentException($"The property {objectType.Name}.{propertyInfo.Name} has no getter.", nameof(propertyInfo));

            var getterDelegateType = typeof(Func<,>).MakeGenericType(objectType, valueType);

            var getter = getMethod.CreateDelegate(getterDelegateType);
            var setter = default(Delegate);

            if (setMethod != null && !isReadOnly)
            {
                var setterDelegateType = typeof(Action<,>).MakeGenericType(objectType, valueType);

                setter = setMethod.CreateDelegate(setterDelegateType);
            }

            var accessorType = typeof(PropertyAccessor<,>).MakeGenericType(objectType, valueType);

            return (IPropertyAccessor)Activator.CreateInstance(accessorType, propertyInfo.Name, getter, setter);
        }

        /// <summary>
        /// Finds the opposite accessor in the property that originally declared the given one.
        /// </summary>
        /// <param name="accessor">The existing accessor of an overriding property, can be null.</param>
        /// <param name="isGetter">Whether the getter or the setter is searched.</param>
        /// <returns>The found accessor, or null if the property is not an override or the base property does not have it.</returns>
        private static MethodInfo FindBaseAccessor(MethodInfo accessor, bool isGetter)
        {
            if (accessor == null || !accessor.IsVirtual)
                return null;

            var baseAccessor = accessor.GetBaseDefinition();

            // not an override, the property itself is the original declaration
            // (compared by the declaring type, MethodInfo equality also compares the reflected type)
            if (baseAccessor.DeclaringType == accessor.DeclaringType)
                return null;

            // matched by the accessor, not by the name: the name can be reused by a property hidden with "new"
            foreach (var property in baseAccessor.DeclaringType.GetProperties(DeclaredPropertiesFlags))
            {
                if (property.GetMethod == baseAccessor || property.SetMethod == baseAccessor)
                    return isGetter ? property.GetMethod : property.SetMethod;
            }

            return null;
        }
    }
}
