using System;
using System.Collections.Generic;
using System.Reflection;

namespace Tetriblox.Infrastructure.DI
{
    /// <summary>
    /// A lightweight, allocation-conscious Dependency Injection container for Tetriblox.
    /// Supports interface-to-implementation binding, instance registration, and basic constructor auto-wiring.
    /// </summary>
    public class DIContainer
    {
        private readonly Dictionary<Type, Type> _bindings = new();
        private readonly Dictionary<Type, object> _instances = new();
        private readonly HashSet<Type> _resolvingTypes = new(); // Detects circular dependencies

        /// <summary>
        /// Registers an interface or base class mapping to a concrete type.
        /// </summary>
        public void Register<TInterface, TConcrete>() where TConcrete : class, TInterface
        {
            Type serviceType = typeof(TInterface);
            _bindings[serviceType] = typeof(TConcrete);
        }

        /// <summary>
        /// Registers a specific singleton instance of a service.
        /// </summary>
        public void RegisterInstance<TInterface>(TInterface instance) where TInterface : class
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            _instances[typeof(TInterface)] = instance;
        }

        /// <summary>
        /// Resolves a registered service, auto-wiring its constructor dependencies if necessary.
        /// </summary>
        public TService Resolve<TService>() where TService : class
        {
            return (TService)Resolve(typeof(TService));
        }

        /// <summary>
        /// Resolves a registered service by Type.
        /// </summary>
        public object Resolve(Type type)
        {
            // 1. Check if there is already a registered singleton instance
            if (_instances.TryGetValue(type, out var instance))
            {
                return instance;
            }

            // 2. Find the mapped implementation type
            if (!_bindings.TryGetValue(type, out var concreteType))
            {
                // If it's a concrete class and not explicitly registered, try to resolve it directly
                if (!type.IsInterface && !type.IsAbstract)
                {
                    concreteType = type;
                }
                else
                {
                    throw new InvalidOperationException($"Type {type.FullName} is not registered in the DI Container.");
                }
            }

            // 3. Detect circular dependencies
            if (!_resolvingTypes.Add(concreteType))
            {
                throw new InvalidOperationException($"Circular dependency detected while resolving type {concreteType.FullName}");
            }

            try
            {
                // 4. Find constructors
                var constructors = concreteType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
                if (constructors.Length == 0)
                {
                    // Parameterless fallback
                    var created = Activator.CreateInstance(concreteType);
                    if (created == null) throw new InvalidOperationException($"Failed to instantiate type {concreteType.FullName}");
                    
                    // Cache if it was explicitly bound (treat as singleton lifetime)
                    if (_bindings.ContainsKey(type))
                    {
                        _instances[type] = created;
                    }
                    return created;
                }

                // Pick the constructor with the most parameters (typical auto-wiring behavior)
                ConstructorInfo bestConstructor = constructors[0];
                foreach (var ctor in constructors)
                {
                    if (ctor.GetParameters().Length > bestConstructor.GetParameters().Length)
                    {
                        bestConstructor = ctor;
                    }
                }

                var parametersInfo = bestConstructor.GetParameters();
                object[] parameterInstances = new object[parametersInfo.Length];

                for (int i = 0; i < parametersInfo.Length; i++)
                {
                    parameterInstances[i] = Resolve(parametersInfo[i].ParameterType);
                }

                var resolvedInstance = bestConstructor.Invoke(parameterInstances);
                
                // Cache to act as a singleton
                _instances[type] = resolvedInstance;
                return resolvedInstance;
            }
            finally
            {
                _resolvingTypes.Remove(concreteType);
            }
        }

        /// <summary>
        /// Clears all registrations and instances.
        /// </summary>
        public void Clear()
        {
            _bindings.Clear();
            _instances.Clear();
            _resolvingTypes.Clear();
        }
    }
}
