using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Collections.Properties;

namespace RedSharp.Mvvm.Collections.Helpers
{
    /// <summary>
    /// Shared logic for the explicit read-only implementations of the non-generic <see cref="IList"/>.
    /// </summary>
    internal static class NonGenericListHelper
    {
        /// <summary>
        /// The same rule as in <see cref="List{T}"/>: the value is a <typeparamref name="TItem"/> or null for a nullable type.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsCompatibleObject<TItem>(object value)
        {
            return value is TItem || (value == null && default(TItem) == null);
        }

        /// <summary>
        /// <see cref="ICollection.CopyTo(Array, int)"/> for a typed collection.
        /// </summary>
        public static void CopyTo<TItem>(ICollection<TItem> source, Array array, int index)
        {
            ArgumentsGuard.ThrowIfNull(array, nameof(array));

            if (array is TItem[] typed)
            {
                source.CopyTo(typed, index);

                return;
            }

            if (array.Rank != 1)
                throw new ArgumentException(Resource.Exception_MultidimensionalArray, nameof(array));

            NumericGuard.ThrowIfLessZero(index, nameof(index));
            NumericGuard.ThrowIfGreater(source.Count, array.Length - index, nameof(index));

            // throws InvalidCastException for an incompatible element type, as Array.Copy does
            foreach (var item in source)
                array.SetValue(item, index++);
        }
    }
}
