using System;
using System.Collections.Generic;
using RedSharp.Mvvm.Components.Interfaces;

namespace RedSharp.Mvvm.Components.Utils
{
    /// <summary>
    /// Compares <see cref="IPropertyAccessor"/> by <see cref="IPropertyAccessor.Name"/>, case-sensitive.
    /// </summary>
    /// <remarks>
    /// With <see cref="TypeRelatedCache{TParameter}"/> the accessor of the most derived type wins,
    /// and repeated registrations of the same property do not create duplicates.
    /// </remarks>
    public sealed class PropertyAccessorNameComparer : IEqualityComparer<IPropertyAccessor>
    {
        public static PropertyAccessorNameComparer Instance { get; } = new PropertyAccessorNameComparer();

        private PropertyAccessorNameComparer()
        { }

        public bool Equals(IPropertyAccessor x, IPropertyAccessor y)
        {
            if (ReferenceEquals(x, y))
                return true;

            if (x == null || y == null)
                return false;

            return string.Equals(x.Name, y.Name, StringComparison.Ordinal);
        }

        public int GetHashCode(IPropertyAccessor obj)
        {
            if (obj == null)
                return 0;

            return StringComparer.Ordinal.GetHashCode(obj.Name);
        }
    }
}
