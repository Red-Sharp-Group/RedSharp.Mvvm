using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RedSharp.General.Helpers;

namespace RedSharp.Mvvm.Abstracts
{
    /// <summary>
    /// Simple implementation of the <see cref="INotifyPropertyChanging"/> and <see cref="INotifyPropertyChanged"/> events
    /// </summary>
    public abstract class ObservableObject : INotifyPropertyChanging, INotifyPropertyChanged
    {
        public static readonly PropertyChangingEventArgs AllPropertiesChangingArguments = new PropertyChangingEventArgs(null);
        public static readonly PropertyChangedEventArgs AllPropertiesChangedArguments = new PropertyChangedEventArgs(null);

        public const float DefaultFloatValuePrecision = 0.0001f;
        public const double DefaultDoubleValuePrecision = 0.0001d; 

        /// <inheritdoc/>
        public event PropertyChangingEventHandler PropertyChanging;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// Should be called before the value is changed
        /// </summary>
        /// <remarks>
        /// Performs call in try catch statement
        /// </remarks>
        protected void RaisePropertyChanging([CallerMemberName] string property = null)
        {
            if (string.IsNullOrEmpty(property))
                PropertyChanging.InvokeSafe(this, AllPropertiesChangingArguments);
            else
                PropertyChanging.InvokeSafe(this, property);
        }

        /// <summary>
        /// Should be called after the value is changed
        /// </summary>
        /// <remarks>
        /// Performs call in try catch statement
        /// </remarks>
        protected void RaisePropertyChanged([CallerMemberName] string property = null)
        {
            if (string.IsNullOrEmpty(property))
                PropertyChanged.InvokeSafe(this, AllPropertiesChangedArguments);
            else
                PropertyChanged.InvokeSafe(this, property);
        }


        /// <summary>
        /// Should be called before the value is changed
        /// </summary>
        /// <remarks>
        /// Performs call in try catch statement.
        /// <br/>This version is for the cases when the property is repetitive so arguments was pre-cached
        /// </remarks>
        protected void RaisePropertyChanging(PropertyChangingEventArgs arguments) => PropertyChanging.InvokeSafe(this, arguments);


        /// <summary>
        /// Should be called after the value is changed
        /// </summary>
        /// <remarks>
        /// Performs call in try catch statement.
        /// <br/>This version is for the cases when the property is repetitive so arguments was pre-cached
        /// </remarks>
        protected void RaisePropertyChanged(PropertyChangedEventArgs arguments) => PropertyChanged.InvokeSafe(this, arguments);

        /// <summary>
        /// Sets the value with calling of corresponding events
        /// </summary>
        /// <remarks>
        /// Does not provide equality check.
        /// <br/>Can be overridden for cases like a validation providing
        /// </remarks>
        protected virtual void SetValue<TValue>(ref TValue field, TValue value, [CallerMemberName] string propertyName = null)
        {
            RaisePropertyChanging(propertyName);

            field = value;

            RaisePropertyChanged(propertyName);
        }

        /// <summary>
        /// Special version of "compare and set" for strings
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected bool CompareAndSetStringValue(ref string field, string value, StringComparison comparison = StringComparison.Ordinal, [CallerMemberName] string propertyName = null)
        {
            if (string.Equals(field, value, comparison))
                return false;

            SetValue(ref field, value, propertyName);

            return true;
        }

        /// <summary>
        /// Special version of "compare and set" for float numbers
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected bool CompareAndSetValueWithPrecision(ref float field, float value, float precision = DefaultFloatValuePrecision, [CallerMemberName] string propertyName = null)
        {
            // Equals handles NaN and infinities: NaN.Equals(NaN) and Inf.Equals(Inf) are true,
            // while the subtraction below yields NaN for them and never satisfies the precision check
            if (field.Equals(value) || Math.Abs(field - value) < precision)
                return false;

            SetValue(ref field, value, propertyName);

            return true;
        }

        /// <summary>
        /// Special version of "compare and set" for double numbers
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected bool CompareAndSetValueWithPrecision(ref double field, double value, double precision = DefaultDoubleValuePrecision, [CallerMemberName] string propertyName = null)
        {
            // Equals handles NaN and infinities, see the float version
            if (field.Equals(value) || Math.Abs(field - value) < precision)
                return false;

            SetValue(ref field, value, propertyName);

            return true;
        }


        /// <summary>
        /// Regular version of "compare and set" for any values, uses default comparer
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected bool CompareAndSetValue<TValue>(ref TValue field, TValue value, [CallerMemberName] string propertyName = null)
        {
            return CompareAndSetValue(ref field, value, EqualityComparer<TValue>.Default, propertyName);
        }

        /// <summary>
        /// Regular version of "compare and set" for any values, uses given comparer
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected bool CompareAndSetValue<TValue>(ref TValue field, TValue value, IEqualityComparer<TValue> comparer, [CallerMemberName] string propertyName = null)
        {
            ArgumentsGuard.ThrowIfNull(comparer, nameof(comparer));

            if (comparer.Equals(field, value))
                return false;

            SetValue(ref field, value, propertyName);

            return true;
        }
    }
}
