using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace DCNLLS.Collections;

/// <inheritdoc cref="IDictionary{TKey, TValue}" />
///  <summary>
///  Acts as a utility wrapper for <see cref="T:System.Collections.Generic.Dictionary`2">Dictionary{TKey,TValue}</see>. Useful for working around namespace conflicts with <see cref="T:Godot.Collections.Dictionary">Godot.Collections.Dictionary</see>.
///  Dotnet dictionaries provide more memory and CPU performance than Godot's, so it is generally wise to prefer using this or <see cref="T:System.Collections.Generic.Dictionary`2">Dictionary{TKey,TValue}</see>.
///  </summary>
///  <typeparam name="TKey">The type of the keys used in the dictionary</typeparam>
///  <typeparam name="TValue">The type of the values used in the dictionary</typeparam>
/// 
///  <seealso cref="T:System.Collections.Generic.Dictionary`2">Dictionary{TKey,TValue}</seealso>
///  <seealso cref="T:Godot.Collections.Dictionary">Godot.Collections.Dictionary</seealso>
///  <seealso cref="T:DCNLLS.Collections.NativeList`1">NativeList{T}</seealso>
public class NativeDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue> where TKey : notnull
{
    public Dictionary<TKey,TValue>.KeyCollection Keys => _dictionary.Keys;
    public Dictionary<TKey, TValue>.ValueCollection Values => _dictionary.Values;
    
    private readonly Dictionary<TKey, TValue> _dictionary;

    public NativeDictionary()
    {
        _dictionary = new Dictionary<TKey, TValue>();
    }

    public NativeDictionary(IDictionary<TKey, TValue> dictionary)
    {
        _dictionary = new Dictionary<TKey, TValue>(dictionary);
    }

    private NativeDictionary(Dictionary<TKey, TValue> dictionary)
    {
        _dictionary = dictionary;
    }
    
    public static implicit operator Dictionary<TKey, TValue>(NativeDictionary<TKey, TValue> list)
    {
        return list._dictionary;
    }

    public static implicit operator NativeDictionary<TKey, TValue>(Dictionary<TKey, TValue> list)
    {
        return new NativeDictionary<TKey, TValue>(list);
    }
    
    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
    {
        return _dictionary.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)_dictionary).GetEnumerator();
    }

    public void Add(KeyValuePair<TKey, TValue> item)
    {
        _dictionary.Add(item.Key, item.Value);
    }

    public void Clear()
    {
        _dictionary.Clear();
    }

    public bool Contains(KeyValuePair<TKey, TValue> item)
    {
        return _dictionary.ContainsKey(item.Key);
    }

    public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
    {
        ((IDictionary<TKey, TValue>)_dictionary).CopyTo(array, arrayIndex);
    }

    public bool Remove(KeyValuePair<TKey, TValue> item)
    {
        return _dictionary.Remove(item.Key);
    }

    public int Count => _dictionary.Count;

    public bool IsReadOnly => ((IDictionary<TKey, TValue>)_dictionary).IsReadOnly;

    public void Add(TKey key, TValue value)
    {
        _dictionary.Add(key, value);
    }
    
    public bool ContainsKey(TKey key) => _dictionary.ContainsKey(key);
    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        return _dictionary.TryGetValue(key, out value);
    }

    public bool Remove(TKey key)
    {
        return _dictionary.Remove(key);
    }

    public TValue this[TKey key]
    {
        get => _dictionary[key];
        set => _dictionary[key] = value;
    }

    IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => _dictionary.Keys;

    IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => _dictionary.Values;

    ICollection<TKey> IDictionary<TKey, TValue>.Keys => _dictionary.Keys;

    ICollection<TValue> IDictionary<TKey, TValue>.Values => _dictionary.Values;
}