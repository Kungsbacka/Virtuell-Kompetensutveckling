using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple service locator pattern for dependency injection
/// </summary>
public static class ServiceLocator {
    private static readonly Dictionary<System.Type, object> _services = new();

    /// <summary>
    /// Register a service instance
    /// </summary>
    public static void Register<T>(T service) where T : class {
        _services[typeof(T)] = service;
    }

    /// <summary>
    /// Register a service instance with a specific type
    /// </summary>
    public static void Register<T>(object service) where T : class {
        _services[typeof(T)] = service;
    }

    /// <summary>
    /// Get a service instance
    /// </summary>
    public static T Get<T>() where T : class {
        if (_services.TryGetValue(typeof(T), out var service)) {
            return service as T;
        }
        return null;
    }

    /// <summary>
    /// Get a service instance, or find it in the scene if not registered
    /// </summary>
    public static T GetOrFind<T>() where T : class {
        var service = Get<T>();
        if (service == null) {
            if (typeof(T).IsInterface) {
                // We search for ALL MonoBehaviours in the scene
                // and find the first one that implements the interface T
                var allComponents = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                foreach (var component in allComponents) {
                    if (component is T found) {
                        service = found;
                        Register(found);
                    }
                }
            } else if (typeof(T).IsSubclassOf(typeof(MonoBehaviour))) {
                if (Object.FindFirstObjectByType(typeof(T)) is T foundObject) {
                    service = foundObject;
                    Register(service);
                }
            }
        }
        return service;
    }

    /// <summary>
    /// Check if a service is registered
    /// </summary>
    public static bool IsRegistered<T>() where T : class {
        return _services.ContainsKey(typeof(T));
    }

    /// <summary>
    /// Unregister a service
    /// </summary>
    public static void Unregister<T>() where T : class {
        _services.Remove(typeof(T));
    }

    /// <summary>
    /// Clear all registered services
    /// </summary>
    public static void Clear() {
        _services.Clear();
    }
}
