using System;
using System.Reflection;

namespace DCNLLS.TypeDB;

public record DatabaseProperty(PropertyInfo UnderlyingProperty) : 
    DatabaseValue(UnderlyingProperty.Name, [.. UnderlyingProperty.GetCustomAttributes<Attribute>()], UnderlyingProperty.PropertyType.Name)
{
    public readonly PropertyInfo UnderlyingProperty = UnderlyingProperty;

    public override void Set<T>(object obj, T value)
    {
        UnderlyingProperty.SetValue(obj, value, null);
    }

    public void Set<T>(object obj, T value, object?[] indexes)
    {
        UnderlyingProperty.SetValue(obj, value, indexes);
    }
}