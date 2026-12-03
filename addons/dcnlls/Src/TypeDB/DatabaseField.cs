using System;
using System.Reflection;

namespace DCNLLS.TypeDB;

public record DatabaseField(FieldInfo UnderlyingField) : 
    DatabaseValue(UnderlyingField.Name, [.. UnderlyingField.GetCustomAttributes<Attribute>()], UnderlyingField.FieldType.Name)
{
    public readonly FieldInfo UnderlyingField = UnderlyingField;

    public override void Set<T>(object obj, T value)
    {
        UnderlyingField.SetValue(obj, value);
    }
}