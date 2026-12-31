#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BlackboardTypeRegistry
{
    public static IEnumerable<Type> GetAvailableTypes()
    {
        var builtins = new[]
        {
            typeof(float), typeof(int), typeof(bool), typeof(string),
            typeof(Vector2), typeof(Vector3), typeof(GameObject)
        };

        var custom = TypeCache.GetTypesWithAttribute<BlackboardTypeAttribute>();

        return builtins.Concat(custom);
    }
}
#endif