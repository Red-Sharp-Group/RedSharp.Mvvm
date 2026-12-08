namespace RedSharp.Mvvm.Components.Interfaces
{
    /// <summary>
    /// Reads and writes a property of objects without reflection on every access.
    /// </summary>
    /// <remarks>
    /// The accessor does not hold an object, it is created once per property and used with any instance.
    /// </remarks>
    public interface IPropertyAccessor
    {
        /// <summary>
        /// The name of the property.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Whether the property has no setter, then <see cref="Set(object, object)"/> throws <see cref="System.NotSupportedException"/>.
        /// </summary>
        bool IsReadOnly { get; }

        /// <summary>
        /// Reads the property of the object.
        /// </summary>
        /// <exception cref="System.ArgumentNullException"><paramref name="obj"/> is null.</exception>
        /// <exception cref="System.InvalidCastException"><paramref name="obj"/> is not of the type of the accessor.</exception>
        object Get(object obj);

        /// <summary>
        /// Writes the property of the object.
        /// </summary>
        /// <exception cref="System.NotSupportedException">The property is read-only.</exception>
        /// <exception cref="System.ArgumentNullException"><paramref name="obj"/> is null.</exception>
        /// <exception cref="System.InvalidCastException">
        /// <paramref name="obj"/> or <paramref name="value"/> are not of the types of the accessor.
        /// </exception>
        /// <exception cref="System.NullReferenceException"><paramref name="value"/> is null and the property is of a value type.</exception>
        void Set(object obj, object value);
    }

    /// <summary>
    /// Typed <see cref="IPropertyAccessor"/>, the access does not box values.
    /// </summary>
    /// <typeparam name="TObject">
    /// The type that declares the property. Contravariant: an accessor of a base class
    /// can be used as an accessor of its derived class.
    /// </typeparam>
    /// <typeparam name="TValue">The type of the property.</typeparam>
    public interface IPropertyAccessor<in TObject, TValue> : IPropertyAccessor
    {
        /// <summary>
        /// Reads the property of the object.
        /// </summary>
        /// <exception cref="System.ArgumentNullException"><paramref name="obj"/> is null.</exception>
        TValue Get(TObject obj);

        /// <summary>
        /// Writes the property of the object.
        /// </summary>
        /// <exception cref="System.NotSupportedException">The property is read-only.</exception>
        /// <exception cref="System.ArgumentNullException"><paramref name="obj"/> is null.</exception>
        void Set(TObject obj, TValue value);
    }
}
