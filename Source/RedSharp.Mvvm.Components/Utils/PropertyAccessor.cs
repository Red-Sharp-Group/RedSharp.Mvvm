using System;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Components.Interfaces;
using RedSharp.Mvvm.Interfaces;

namespace RedSharp.Mvvm.Components.Utils
{
    /// <summary>
    /// <see cref="IPropertyAccessor{TObject, TValue}"/> over delegates.
    /// </summary>
    /// <remarks>
    /// Usually created by <see cref="Helpers.PropertyAccessorHelper.CreateForPropertyInfo"/>,
    /// can be created directly with lambdas as well.
    /// <br/>Immutable and thread-safe by itself, the thread safety of the access depends on the property.
    /// </remarks>
    /// <typeparam name="TObject">The type that declares the property, a class.</typeparam>
    /// <typeparam name="TValue">The type of the property.</typeparam>
    public class PropertyAccessor<TObject, TValue> : IPropertyAccessor<TObject, TValue>
    {
        private readonly Func<TObject, TValue> _getter;
        private readonly Action<TObject, TValue> _setter;

        /// <param name="name">The name of the property.</param>
        /// <param name="getter">Reads the property of the given object.</param>
        /// <param name="setter">Writes the property of the given object, null for a read-only property.</param>
        /// <exception cref="ArgumentNullException"><paramref name="getter"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or empty.</exception>
        public PropertyAccessor(string name, Func<TObject, TValue> getter, Action<TObject, TValue> setter = null)
        {
            ArgumentsGuard.ThrowIfNullOrEmpty(name, nameof(name));
            ArgumentsGuard.ThrowIfNull(getter, nameof(getter));

            Name = name;

            _getter = getter;
            _setter = setter;
        }

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public bool IsReadOnly => _setter == null;

        object IPropertyAccessor.Get(object obj) => Get((TObject)obj);

        /// <inheritdoc/>
        public TValue Get(TObject obj)
        {
            ArgumentsGuard.ThrowIfNull(obj, nameof(obj));

            return _getter.Invoke(obj);
        }

        void IPropertyAccessor.Set(object obj, object value) => Set((TObject)obj, (TValue)value);

        /// <inheritdoc/>
        public void Set(TObject obj, TValue value)
        {
            if (IsReadOnly)
                throw new NotSupportedException();

            ArgumentsGuard.ThrowIfNull(obj, nameof(obj));

            _setter.Invoke(obj, value);
        }
    }
}
