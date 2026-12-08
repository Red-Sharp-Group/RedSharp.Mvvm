using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;
using RedSharp.General.Helpers;
using RedSharp.Mvvm.Bindings.Entities;
using RedSharp.Mvvm.Bindings.Interfaces;
using RedSharp.Mvvm.Bindings.Properties;
using RedSharp.Mvvm.Components.Helpers;
using RedSharp.Mvvm.Components.Interfaces;
using RedSharp.Mvvm.Components.Utils;

namespace RedSharp.Mvvm.Bindings.Helpers
{
    /// <summary>
    /// Simplifies the process of binding creation
    /// </summary>
    public static class BindingBuilderHelper
    {
        /// <summary>
        /// A step of the builder: creates one chain of the expression.
        /// </summary>
        /// <remarks>
        /// The nodes are immutable and form a list from the last step to the first one,
        /// so a builder can be continued several times (branched) without affecting the other branches.
        /// </remarks>
        internal sealed class BuilderChainNode
        {
            public BuilderChainNode(BuilderChainNode previous, Func<IBindingChain> factory)
            {
                Previous = previous;
                Factory = factory;
                Count = previous == null ? 1 : previous.Count + 1;
            }

            public BuilderChainNode Previous { get; }

            /// <summary>
            /// Creates a new chain on every call: the chains have a state (the target, the subscription, the value),
            /// they cannot be shared by expressions.
            /// </summary>
            /// <remarks>
            /// Can capture only stateless things: accessors, converters, the input object.
            /// </remarks>
            public Func<IBindingChain> Factory { get; }

            /// <summary>
            /// The number of the chains up to this node, including it.
            /// </summary>
            public int Count { get; }
        }

        /// <summary>
        /// Describes the binding expression being built, the chains are created only by
        /// <see cref="CompleteExpression"/> and <see cref="CompleteComponent"/>.
        /// </summary>
        /// <remarks>
        /// Immutable: every step returns a new builder, so a builder can be used as a template,
        /// f.e. continued in different ways or completed several times, every expression gets its own chains.
        /// <br/>A default instance is empty and cannot be used, a builder is started by Bind on an observable object.
        /// </remarks>
        public struct BindingBuilder<TValue>
        {
            internal BindingBuilder(BuilderChainNode last) => Last = last;

            internal BuilderChainNode Last { get; }
        }

        /// <summary>
        /// Starts the binding builder by creating the first two chains with the observable object.
        /// </summary>
        /// <remarks>
        /// The property is taken from the expression, it is not compiled: the accessor is created by
        /// <see cref="PropertyAccessorHelper.CreateForPropertyInfo"/> on every call.
        /// <br/>The binding is two-way if the property has a setter (non-public too) and <paramref name="readOnly"/> is false.
        /// </remarks>
        /// <param name="input">The observable object.</param>
        /// <param name="property">The direct access to a property of the parameter, f.e. <c>x => x.Name</c>.</param>
        /// <param name="readOnly">Forbids the writing even if the property has a setter.</param>
        /// <exception cref="ArgumentNullException"><paramref name="input"/> or <paramref name="property"/> is null.</exception>
        /// <exception cref="ArgumentException">The expression is not a direct access to a property of the parameter.</exception>
        public static BindingBuilder<TValue> Bind<TInput, TValue>(this TInput input,
                                                                  Expression<Func<TInput, TValue>> property,
                                                                  bool readOnly = false) where TInput : INotifyPropertyChanged
        {
            ArgumentsGuard.ThrowIfNull(input, nameof(input));

            return Start(input, GetAccessor(property, readOnly));
        }

        /// <summary>
        /// Starts the binding builder by creating the first two chains with the observable object
        /// </summary>
        public static BindingBuilder<TValue> Bind<TInput, TValue>(this TInput input,
                                                                  string name,
                                                                  Func<TInput, TValue> getter,
                                                                  Action<TInput, TValue> setter = null) where TInput : INotifyPropertyChanged
        {
            ArgumentsGuard.ThrowIfNull(input, nameof(input));

            return Start(input, new PropertyAccessor<TInput, TValue>(name, getter, setter));
        }

        /// <summary>
        /// Continues binding expression with the observable object.
        /// </summary>
        /// <remarks>
        /// See <see cref="Bind{TInput, TValue}(TInput, Expression{Func{TInput, TValue}}, bool)"/> about the expression.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="property"/> is null.</exception>
        /// <exception cref="ArgumentException">The expression is not a direct access to a property of the parameter.</exception>
        public static BindingBuilder<TValue> Bind<TInput, TValue>(this BindingBuilder<TInput> builder,
                                                                  Expression<Func<TInput, TValue>> property,
                                                                  bool readOnly = false) where TInput : INotifyPropertyChanged
        {
            return Continue(builder, GetAccessor(property, readOnly));
        }

        /// <summary>
        /// Continues binding expression with the observable object
        /// </summary>
        public static BindingBuilder<TValue> Bind<TInput, TValue>(this BindingBuilder<TInput> builder,
                                                                  string name,
                                                                  Func<TInput, TValue> getter,
                                                                  Action<TInput, TValue> setter = null) where TInput : INotifyPropertyChanged
        {
            return Continue(builder, new PropertyAccessor<TInput, TValue>(name, getter, setter));
        }

        /// <summary>
        /// Starts the binding builder by creating the first two chains with the observable object.
        /// </summary>
        /// <remarks>
        /// The accessor is used as is: the chain listens to <see cref="IPropertyAccessor.Name"/>,
        /// the binding is two-way unless <see cref="IPropertyAccessor.IsReadOnly"/>.
        /// <br/>An accessor of a base class fits too (<see cref="IPropertyAccessor{TObject, TValue}"/> is contravariant).
        /// </remarks>
        /// <param name="input">The observable object.</param>
        /// <param name="accessor">The accessor of the property, f.e. created once and shared by many bindings.</param>
        /// <exception cref="ArgumentNullException"><paramref name="input"/> or <paramref name="accessor"/> is null.</exception>
        public static BindingBuilder<TValue> Bind<TInput, TValue>(this TInput input, IPropertyAccessor<TInput, TValue> accessor) where TInput : INotifyPropertyChanged
        {
            ArgumentsGuard.ThrowIfNull(input, nameof(input));
            ArgumentsGuard.ThrowIfNull(accessor, nameof(accessor));

            return Start(input, accessor);
        }

        /// <summary>
        /// Continues binding expression with the observable object.
        /// </summary>
        /// <remarks>
        /// See <see cref="Bind{TInput, TValue}(TInput, IPropertyAccessor{TInput, TValue})"/> about the accessor.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="accessor"/> is null.</exception>
        public static BindingBuilder<TValue> Bind<TInput, TValue>(this BindingBuilder<TInput> builder, IPropertyAccessor<TInput, TValue> accessor) where TInput : INotifyPropertyChanged
        {
            ArgumentsGuard.ThrowIfNull(accessor, nameof(accessor));

            return Continue(builder, accessor);
        }

        /// <summary>
        /// Continues binding expression with value converting
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="converter"/> is null.</exception>
        /// <exception cref="ArgumentException">The builder is not started.</exception>
        public static BindingBuilder<TOutput> Convert<TInput, TOutput>(this BindingBuilder<TInput> builder, Func<TInput, TOutput> converter)
        {
            ThrowIfEmpty(builder);
            ArgumentsGuard.ThrowIfNull(converter, nameof(converter));

            return new BindingBuilder<TOutput>(new BuilderChainNode(builder.Last, () => new ConverterChain<TInput, TOutput>(converter)));
        }

        /// <summary>
        /// Completes binding expression builder and returns fully formed expression
        /// </summary>
        /// <remarks>
        /// Every call creates new chains, the builder can be completed several times.
        /// <br/>The result must be disposed by the caller when it is not needed anymore, see <see cref="IReadOnlyBindingExpression{TValue}"/>.
        /// </remarks>
        /// <exception cref="ArgumentException">The builder is not started.</exception>
        public static IBindingExpression<TValue> CompleteExpression<TValue>(this BindingBuilder<TValue> builder)
        {
            return new BindingExpression<TValue>(CreateChains(builder));
        }

        /// <summary>
        /// Completes binding expression builder and returns an expression as a component to include.
        /// </summary>
        /// <remarks>
        /// Every call creates new chains, the builder can be completed several times.
        /// <br/>The result must be disposed by the caller when it is not needed anymore, see <see cref="IReadOnlyBindingExpression{TValue}"/>.
        /// </remarks>
        /// <exception cref="ArgumentException">The builder is not started.</exception>
        public static BindingComponent<TValue> CompleteComponent<TValue>(this BindingBuilder<TValue> builder, string propertyName)
        {
            return new BindingComponent<TValue>(CreateChains(builder), propertyName);
        }

        private static BindingBuilder<TValue> Start<TInput, TValue>(TInput input, IPropertyAccessor<TInput, TValue> accessor) where TInput : INotifyPropertyChanged
        {
            var inputNode = new BuilderChainNode(null, () =>
            {
                var chain = new FixedValueChain<TInput>();

                chain.ForceUpdateTarget(input);

                return chain;
            });

            return Continue(new BindingBuilder<TInput>(inputNode), accessor);
        }

        private static BindingBuilder<TValue> Continue<TInput, TValue>(BindingBuilder<TInput> builder, IPropertyAccessor<TInput, TValue> accessor) where TInput : INotifyPropertyChanged
        {
            ThrowIfEmpty(builder);

            return new BindingBuilder<TValue>(new BuilderChainNode(builder.Last, () => new NotifyPropertyChangedChain<TInput, TValue>(accessor)));
        }

        /// <exception cref="ArgumentException">The builder is not started.</exception>
        private static void ThrowIfEmpty<TValue>(BindingBuilder<TValue> builder)
        {
            if (builder.Last == null)
                throw new ArgumentException(Resource.Exception_BindingBuilderEmpty, nameof(builder));
        }

        /// <summary>
        /// Creates new chains of the builder, from the first to the last.
        /// </summary>
        private static IBindingChain[] CreateChains<TValue>(BindingBuilder<TValue> builder)
        {
            ThrowIfEmpty(builder);

            var result = new IBindingChain[builder.Last.Count];

            for (var node = builder.Last; node != null; node = node.Previous)
                result[node.Count - 1] = node.Factory.Invoke();

            return result;
        }

        /// <summary>
        /// Creates the accessor for the property used in the expression.
        /// </summary>
        private static IPropertyAccessor<TInput, TValue> GetAccessor<TInput, TValue>(Expression<Func<TInput, TValue>> property, bool readOnly)
        {
            ArgumentsGuard.ThrowIfNull(property, nameof(property));

            var body = property.Body;

            // f.e. "x => x.IntValue" as Func<T, object> or Func<T, long>: the accessor is typed by the property,
            // so it cannot be used as is, the conversion has to be a separate chain
            if (body is UnaryExpression unary && (unary.NodeType == ExpressionType.Convert || unary.NodeType == ExpressionType.ConvertChecked))
            {
                if (unary.Operand is MemberExpression convertedMember && convertedMember.Member is PropertyInfo convertedProperty)
                    throw new ArgumentException(string.Format(Resource.Exception_PropertyExpressionConverted, property, convertedProperty.PropertyType, typeof(TValue)), nameof(property));

                throw new ArgumentException(string.Format(Resource.Exception_PropertyExpressionNotDirect, property), nameof(property));
            }

            // only "x => x.Property": the chain subscribes to the parameter, so a nested access ("x => x.A.B")
            // would listen to the parameter for a property of another object and never be updated
            if (!(body is MemberExpression member) || !(member.Member is PropertyInfo propertyInfo) || member.Expression != property.Parameters[0])
                throw new ArgumentException(string.Format(Resource.Exception_PropertyExpressionNotDirect, property), nameof(property));

            //if the cast fails then something wrong with our implementation
            var accessor = (IPropertyAccessor<TInput, TValue>) PropertyAccessorHelper.CreateForPropertyInfo(propertyInfo, readOnly);

            return accessor;
        }
    }
}
