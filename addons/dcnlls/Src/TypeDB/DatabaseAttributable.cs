using System;
using System.Collections.Generic;

namespace DCNLLS.TypeDB;

public abstract record DatabaseAttributable(Attribute[] Attributes)
{
    public T? GetAttribute<T>() where T : Attribute
    {
        for (int i = 0; i < Attributes.Length; i++)
        {
            Attribute attr = Attributes[i];
            if (attr is T desiredAttribute)
                return desiredAttribute;
        }

        return null;
    }

    public IEnumerable<T> GetAttributes<T>() where T : Attribute
    {
        for (int i = 0; i < Attributes.Length; i++)
        {
            Attribute attribute = Attributes[i];
            if (attribute is T desiredAttribute)
                yield return desiredAttribute;
        }
    }
}