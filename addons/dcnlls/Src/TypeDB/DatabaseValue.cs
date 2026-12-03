using System;

namespace DCNLLS.TypeDB;

public abstract record DatabaseValue(string Name, Attribute[] Attributes, string Type) : DatabaseAttributable(Attributes)
{
    public abstract void Set<T>(object obj, T value);

    public override string ToString()
    {
        return Name;
    }
}