using System;
using System.Collections.Generic;

namespace DesiDrift.Core
{
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            _services[typeof(T)] = service;
        }

        public static void Register<TInterface, TImpl>(TImpl service)
            where TInterface : class where TImpl : class, TInterface
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            _services[typeof(TInterface)] = service;
            _services[typeof(TImpl)] = service;
        }

        public static T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var service)) return (T)service;
            throw new InvalidOperationException($"Service {typeof(T).Name} is not registered. Register it in GameManager.");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out var found))
            {
                service = (T)found;
                return true;
            }
            service = null;
            return false;
        }

        public static bool IsRegistered<T>() where T : class => _services.ContainsKey(typeof(T));

        public static void Clear() => _services.Clear();
    }
}
