using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DCNLLS.Collections;

namespace DCNLLS.TypeDB;

public record DatabaseType : DatabaseAttributable
{
    public readonly NativeList<DatabaseType> DirectDescendants = new NativeList<DatabaseType>();
    public readonly NativeList<string> AllDescendants = new NativeList<string>();
    
    public readonly DatabaseValue[] Values;
    public readonly DatabaseField[] Fields;
    public readonly DatabaseProperty[] Properties;
    public readonly DatabaseMethod[] Methods;

    private readonly NativeDictionary<string, DatabaseValue> _values;
    
    public DatabaseAssembly DatabaseAssembly { get; init; }
    public string TypeName { get; init; }
    public DatabaseType? BaseType { get; init; }
    public Type UnderlyingType { get; init; }
    public string ScriptPath { get; init; }

    public DatabaseType(DatabaseAssembly DatabaseAssembly, string TypeName, DatabaseType? BaseType, Type UnderlyingType, string ScriptPath) 
        : base([.. UnderlyingType.GetCustomAttributes<Attribute>()])
    {
        this.DatabaseAssembly = DatabaseAssembly;
        this.TypeName = TypeName;
        this.BaseType = BaseType;
        this.UnderlyingType = UnderlyingType;
        this.ScriptPath = ScriptPath;

        NativeList<DatabaseValue> values = [];
        NativeList<DatabaseField> fields = [];
        NativeList<DatabaseProperty> properties = [];
        
        NativeList<DatabaseMethod> methods = [];

        foreach (MemberInfo member in UnderlyingType.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            switch (member)
            {
                case FieldInfo field:
                {
                    DatabaseField dbField = new DatabaseField(field);
                    fields.Add(dbField);
                    values.Add(dbField);
                } break;
                case PropertyInfo property:
                {
                    DatabaseProperty dbProperty = new DatabaseProperty(property);
                    properties.Add(dbProperty);
                    values.Add(dbProperty);
                } break;
                case MethodInfo method:
                {
                    if (method.ReturnType.Name == "Type")
                        continue;
                    
                    methods.Add(new DatabaseMethod(method));
                } break;
            }
        }
        
        Values = [.. values];
        Fields = [.. fields];
        Properties = [.. properties];
        _values = Values.ToDictionary(value => value.Name, value => value);
        
        Methods = [.. methods];
    }

    public override string ToString()
    {
        return $"{TypeName} ({DatabaseAssembly.Name})";
    }

    public void Deconstruct(out DatabaseAssembly DatabaseAssembly, out string TypeName, out DatabaseType? BaseType, out Type UnderlyingType, out string ScriptPath)
    {
        DatabaseAssembly = this.DatabaseAssembly;
        TypeName = this.TypeName;
        BaseType = this.BaseType;
        UnderlyingType = this.UnderlyingType;
        ScriptPath = this.ScriptPath;
    }

    public DatabaseValue? GetValue(string name) => _values.GetValueOrDefault(name);
    public DatabaseField? GetField(string name) => GetValue(name) as DatabaseField;
    public DatabaseProperty? GetProperty(string name) => GetValue(name) as DatabaseProperty;

    public DatabaseValue? GetInheritedValue(string name)
    {
        DatabaseType? type = this;
        while (type != null)
        {
            if (type._values.TryGetValue(name, out DatabaseValue? value))
                return value;
            
            type = type.BaseType;
        }

        return null;
    }
    
    /// <summary>
    /// Finds the first method which matches the specified name
    /// </summary>
    /// <param name="name">The name of the method to look for</param>
    /// <returns>Null if no methods with that name exist, or a method with a matching name</returns>
    public DatabaseMethod? GetMethod(string name)
    {
        foreach (DatabaseMethod method in Methods)
        {
            if (method.Name == name)
                return method;
        }
        
        return null;
    }
    
    public IEnumerable<DatabaseValue> GetAllValues(bool baseFirst = true)
    {
        NativeList<DatabaseType> searchTypes = GetTypeHierarchy(baseFirst);
        foreach (DatabaseType searchType in searchTypes)
        {
            foreach (DatabaseValue member in searchType.Values)
            {
                yield return member;
            }
        }
    }

    public IEnumerable<DatabaseField> GetAllFields(bool baseFirst = true)
    {
        NativeList<DatabaseType> searchTypes = GetTypeHierarchy(baseFirst);
        foreach (DatabaseType searchType in searchTypes)
        {
            foreach (DatabaseField field in searchType.Fields)
            {
                yield return field;
            }
        }
    }
    
    public IEnumerable<DatabaseProperty> GetAllProperties(bool baseFirst = true)
    {
        NativeList<DatabaseType> searchTypes = GetTypeHierarchy(baseFirst);
        foreach (DatabaseType searchType in searchTypes)
        {
            foreach (DatabaseProperty member in searchType.Properties)
            {
                yield return member;
            }
        }
    }
    
    public IEnumerable<DatabaseMethod> GetAllMethods(bool baseFirst = true)
    {
        NativeList<DatabaseType> searchTypes = GetTypeHierarchy(baseFirst);
        foreach (DatabaseType searchType in searchTypes)
        {
            foreach (DatabaseMethod member in searchType.Methods)
            {
                yield return member;
            }
        }
    }

    public NativeList<DatabaseType> GetTypeHierarchy(bool baseFirst)
    {
        NativeList<DatabaseType> types = new NativeList<DatabaseType>();
        
        DatabaseType? dbType = this;
        while (dbType != null)
        {
            types.Add(dbType);
            dbType = dbType.BaseType;
        }

        if (baseFirst)
            return [.. types.Reverse()];
        
        return types;
    }
}