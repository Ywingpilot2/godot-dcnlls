using System.Collections.Generic;
using Godot;

namespace DCNLLS.Extensions;

public static class ListExtensions
{
    public static Godot.Collections.Dictionary<TKey, TValue> ToGodotDictionary<[MustBeVariant] TKey,
        [MustBeVariant] TValue>(this IDictionary<TKey, TValue> dictionary)
    {
        return new Godot.Collections.Dictionary<TKey, TValue>(dictionary);
    }
}