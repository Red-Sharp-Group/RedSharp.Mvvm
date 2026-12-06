using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using RedSharp.General.Helpers;

namespace RedSharp.Mvvm.Components.Utils
{
    /// <summary>
    /// Parameters registered for types, a type gets the parameters of all its base types too.
    /// </summary>
    /// <remarks>
    /// The registrations of every type are stored separately, the set of a type with its base types
    /// is composed on the first request and cached. So the order of the registrations does not matter:
    /// the static constructor of a derived class runs before the one of its base class,
    /// but the set is composed only when an instance is created, after all static constructors.
    /// <br/>A registration drops the composed sets, they are composed again on the next request.
    /// The sets already given away are not changed.
    /// <br/>Thread-safe: the request of a composed set is lock-free, the registration and the composition are locked.
    /// <br/>Parameters equal by the comparer are not duplicated: the one registered for a more derived type wins,
    /// within a type the one registered first wins. F.e. property accessors compared by the name
    /// give the accessor of the most derived class.
    /// </remarks>
    public class TypeRelatedCache<TParameter>
    {
        private readonly object _sync = new object();

        /// <summary>
        /// The own registrations of every type, without the base types.
        /// </summary>
        private readonly Dictionary<Type, HashSet<TParameter>> _registered;

        /// <summary>
        /// The composed sets of the requested types, with the base types.
        /// </summary>
        private readonly ConcurrentDictionary<Type, ISet<TParameter>> _composed;

        /// <summary>
        /// Compares the parameters, used by the registered and the composed sets.
        /// </summary>
        private readonly IEqualityComparer<TParameter> _comparer;

        /// <param name="comparer">Compares the parameters, <see cref="EqualityComparer{T}.Default"/> if null.</param>
        public TypeRelatedCache(IEqualityComparer<TParameter> comparer = null)
        {
            _comparer = comparer ?? EqualityComparer<TParameter>.Default;
            _registered = new Dictionary<Type, HashSet<TParameter>>();
            _composed = new ConcurrentDictionary<Type, ISet<TParameter>>();
        }

        /// <summary>
        /// Registers the parameters for the type, they are inherited by all derived types.
        /// </summary>
        /// <remarks>
        /// Repeated registrations are merged, duplicates are ignored.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="parameter"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="parameter"/> is empty.</exception>
        public virtual void RegisterParameters(Type type, params TParameter[] parameter)
        {
            ArgumentsGuard.ThrowIfNull(type, nameof(type));
            ArgumentsGuard.ThrowIfNullOrEmpty(parameter, nameof(parameter));

            lock (_sync)
            {
                if (!_registered.TryGetValue(type, out var registered))
                {
                    registered = new HashSet<TParameter>(_comparer);

                    _registered.Add(type, registered);
                }

                foreach (var item in parameter)
                    registered.Add(item);

                // a registered type can be a base of already composed types
                _composed.Clear();
            }
        }

        /// <summary>
        /// The parameters of the type and all its base types.
        /// </summary>
        /// <remarks>
        /// The set is shared by all requests of the type and must not be modified.
        /// </remarks>
        public virtual ISet<TParameter> GetParametersForType(Type type)
        {
            ArgumentsGuard.ThrowIfNull(type, nameof(type));

            if (_composed.TryGetValue(type, out var result))
                return result;

            // locked together with the registration, so a set composed before a registration cannot be cached after it
            lock (_sync)
            {
                if (!_composed.TryGetValue(type, out result))
                {
                    result = Compose(type);

                    _composed[type] = result;
                }

                return result;
            }
        }

        /// <summary>
        /// Has to be invoked under the lock.
        /// </summary>
        /// <remarks>
        /// Walks from the type to its bases, <see cref="HashSet{T}.UnionWith"/> keeps the already added items,
        /// so an equal parameter of a base type does not replace the one of a derived type.
        /// </remarks>
        private HashSet<TParameter> Compose(Type type)
        {
            var result = new HashSet<TParameter>(_comparer);

            for (var current = type; current != null; current = current.BaseType)
                if (_registered.TryGetValue(current, out var registered))
                    result.UnionWith(registered);

            return result;
        }
    }
}
