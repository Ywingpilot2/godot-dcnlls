using System;
using DCNLLS.TypeDB;
using Godot;

namespace DCNLLS.Extensions;

public static class IoUtils
{
    public static bool ResourceIsType(string resourcePath, string typeName)
    {
        string scriptClass = GetResourceType(resourcePath);
        return scriptClass.Equals(scriptClass, StringComparison.OrdinalIgnoreCase);
    }

    public static bool ResourceIsOfType<T>(string resourcePath) where T : Resource
    {
        string scriptClass = GetResourceType(resourcePath);
        
        return TypeDatabase.IsDescendantOf(scriptClass, typeof(T).Name);
    }

    public static string GetResourceType(string resourcePath)
    {
        string[] dependencies = ResourceLoader.GetDependencies(resourcePath);
        foreach (string dependency in dependencies)
        {
            string path = dependency;
            if (dependency.Contains("::"))
                path = dependency.Split("::", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)[1];
            
            DatabaseType? type = TypeDatabase.DatabaseTypeFromPath(path);
            if (type != null)
                return type.TypeName;
        }
        
        return "Resource";
    }
}