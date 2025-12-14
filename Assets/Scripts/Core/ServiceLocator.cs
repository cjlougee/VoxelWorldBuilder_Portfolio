using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Simple service locator for cross-manager references.
/// Services register in Awake(), consumers lookup in Start().
/// </summary>
public static class Services
{
    private static Dictionary<Type, object> services = new Dictionary<Type, object>();

    /// <summary>
    /// Register a service instance.
    /// </summary>
    public static void Register<T>(T service) where T : class
    {
        var type = typeof(T);
        if (services.ContainsKey(type))
        {
            Debug.LogWarning($"[Services] Overwriting existing {type.Name}");
        }
        services[type] = service;
    }

    /// <summary>
    /// Get a service instance. Returns null if not registered.
    /// </summary>
    public static T Get<T>() where T : class
    {
        var type = typeof(T);
        if (services.TryGetValue(type, out var service))
        {
            return service as T;
        }
        Debug.LogWarning($"[Services] {type.Name} not found");
        return null;
    }

    /// <summary>
    /// Check if a service is registered.
    /// </summary>
    public static bool Has<T>() where T : class
    {
        return services.ContainsKey(typeof(T));
    }

    /// <summary>
    /// Clear all registered services.
    /// </summary>
    public static void Clear()
    {
        services.Clear();
    }
}
