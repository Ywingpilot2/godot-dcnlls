using System;
using System.Linq;
using System.Reflection;
using DCNLLS.Collections;
using Godot;

namespace DCNLLS.TypeDB;

public static class TypeDatabase
{
    private static readonly NativeList<DatabaseAssembly> _assemblies = new NativeList<DatabaseAssembly>();
    public static bool HasInitialized { get; private set; }

    private static bool _busy;
    public static void Initialize()
    {
        if (HasInitialized)
            return;
        
        if (_busy)
            return;
        
        _busy = true;
        Assembly assembly = Assembly.GetExecutingAssembly();
        DatabaseAssembly dbAssembly = new DatabaseAssembly(assembly.GetName().FullName);
        _assemblies.Add(dbAssembly);
        
        foreach (Type type in assembly.GetTypes())
        {
            AddType(type);
        }
        
        HasInitialized = true;
    }

    public static DatabaseAssembly? GetAssembly(string name)
    {
        foreach (DatabaseAssembly assembly in _assemblies)
        {
            if (assembly.Name == name)
                return assembly;
        }
        
        return null;
    }

    private static DatabaseType AddType(Type type)
    {
        DatabaseType? baseType = null;
        if (type.BaseType != null)
        {
            baseType = GetDatabaseType(type.BaseType.Name);
            if (baseType == null)
                baseType = AddType(type.BaseType);
        }
        
        DatabaseAssembly? dbAssembly = GetAssembly(type.Assembly.GetName().FullName);
        if (dbAssembly == null)
        {
            dbAssembly = new DatabaseAssembly(type.Assembly.GetName().FullName);
            _assemblies.Add(dbAssembly);
        }

        string scriptPath = "";
        ScriptPathAttribute? scriptPathAttribute = type.GetCustomAttributes<ScriptPathAttribute>().FirstOrDefault();
        if (scriptPathAttribute != null)
        {
            scriptPath = scriptPathAttribute.Path;
        }
        
        DatabaseType dbType = new DatabaseType(dbAssembly, type.Name, baseType, type, scriptPath);
        if (baseType != null)
            baseType.DirectDescendants.Add(dbType);

        while (baseType != null)
        {
            baseType.AllDescendants.Add(dbType.TypeName);
            baseType = baseType.BaseType;
        }
        
        dbAssembly.AddType(dbType);
        return dbType;
    }

    public static DatabaseType? GetDatabaseType(string typeName, string? assemblyName = null)
    {
        if (string.IsNullOrEmpty(assemblyName))
        {
            foreach (DatabaseAssembly assembly in _assemblies)
            {
                if (assembly.Types.TryGetValue(typeName, out DatabaseType? type) && type != null)
                    return type;
            }
        }
        else
        {
            DatabaseAssembly? assembly = GetAssembly(assemblyName);
            if (assembly == null)
                return null;
            
            if (assembly.Types.TryGetValue(typeName, out DatabaseType? type) && type != null)
                return type;
        }
        
        return null;
    }

    public static DatabaseType? DatabaseTypeFromPath(string path, string? assemblyName = null)
    {
        if (string.IsNullOrEmpty(assemblyName))
        {
            foreach (DatabaseAssembly assembly in _assemblies)
            {
                if (assembly.TypesByPath.TryGetValue(path, out DatabaseType? type) && type != null)
                    return type;
            }
        }
        else
        {
            DatabaseAssembly? assembly = GetAssembly(assemblyName);
            if (assembly == null)
                return null;
            
            if (assembly.TypesByPath.TryGetValue(path, out DatabaseType? type) && type != null)
                return type;
        }
        
        return null;
    }

    public static DatabaseType DatabaseTypeFromSystem(Type type)
    {
        DatabaseAssembly? dbAssembly = GetAssembly(type.Assembly.GetName().FullName);
        if (dbAssembly == null)
        {
            dbAssembly = new DatabaseAssembly(type.Assembly.GetName().FullName);
            _assemblies.Add(dbAssembly);
        }

        if (dbAssembly.Types.TryGetValue(type.Name, out DatabaseType? typeDb) && typeDb != null)
        {
            return typeDb;
        }
        
        return AddType(type);
    }

    public static bool IsDescendantOf(string typeName, string baseName)
    {
        DatabaseType? baseType = GetDatabaseType(baseName);
        if (baseType == null)
            return false;

        return baseType.AllDescendants.Contains(typeName);
    }
}