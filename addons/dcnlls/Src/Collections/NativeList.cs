using System;
using System.Collections;
using System.Collections.Generic;
using Godot;

namespace DCNLLS.Collections;

/// <inheritdoc cref="IList{T}" />
/// 
///  <summary>
///  Acts as a utility wrapper for <see cref="T:System.Collections.Generic.List`1">List{T}</see>. Primarily used to work around namespace conflicts between <see cref="N:Godot.Collections">Godot.Collections</see> and <see cref="N:System.Collections.Generic">System.Collections.Generic</see>
///  Dotnet lists are faster to iterate over and are less memory costly than Godot's, so it is generally wise to prefer using this or <see cref="T:System.Collections.Generic.List`1">List{T}</see> over <see cref="T:Godot.Collections.Array">Godot.Collections.Array</see>
///  </summary>
///  <typeparam name="T">The type of the elements in the list</typeparam>
/// 
///  <remarks>Unlike <see cref="T:System.Collections.Generic.List`1">List{T}</see>, disposed <see cref="T:Godot.GodotObject">GodotObject</see>s are automatically skipped and removed during iteration. <see cref="M:DCNLLS.Collections.NativeList`1.ClearDisposed">ClearDisposed</see> can similarly clear all disposed elements. This behavior can be undesirable due to it shifting the length of the list during iteration.</remarks>
public class NativeList<T> : IList<T>, IReadOnlyList<T>
{
    private readonly List<T> _underlyingList;

    public void AddRange(IEnumerable<T> collection)
    {
        _underlyingList.AddRange(collection);
    }

    public void Add(T item)
    {
        _underlyingList.Add(item);
    }

    public void Clear()
    {
        _underlyingList.Clear();
    }

    public bool Contains(T value)
    {
        return _underlyingList.Contains(value);
    }

    public void CopyTo(T[] array, int arrayIndex)
    {
        _underlyingList.CopyTo(array, arrayIndex);
    }

    public bool Remove(T item)
    {
        return _underlyingList.Remove(item);
    }

    public void CopyTo(Array array, int index)
    {
        ((ICollection)_underlyingList).CopyTo(array, index);
    }

    public int Count => _underlyingList.Count;

    public bool IsSynchronized => ((ICollection)_underlyingList).IsSynchronized;

    public object SyncRoot => ((ICollection)_underlyingList).SyncRoot;

    public bool IsReadOnly => ((IList)_underlyingList).IsReadOnly;

    T IList<T>.this[int index]
    {
        get => _underlyingList[index];
        set => _underlyingList[index] = value;
    }

    public NativeList()
    {
        _underlyingList = new List<T>();
    }

    public NativeList(IEnumerable<T> collection)
    {
        _underlyingList = new List<T>(collection);
    }

    private NativeList(List<T> list)
    {
        _underlyingList = list;
    }

    /// <summary>
    /// Removes all disposed elements from this array.
    /// </summary>
    public void ClearDisposed()
    {
        if (!typeof(T).IsSubclassOf(typeof(GodotObject)))
            return;

        for (int i = 0; i < Count; i++)
        {
            T obj = this[i];
            if (obj is not GodotObject gobject)
                continue;

            if (!GodotObject.IsInstanceValid(gobject))
            {
                RemoveAt(i);
                i--;
            }
        }
    }


    public IEnumerator<T> GetEnumerator()
    {
        for (int i = 0; i < _underlyingList.Count; i++)
        {
            T item = _underlyingList[i];
            if (item is GodotObject gobject && !GodotObject.IsInstanceValid(gobject))
            {
                _underlyingList.RemoveAt(i);
                i--;
                continue;
            }
            
            yield return item;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public int IndexOf(T item)
    {
        return _underlyingList.IndexOf(item);
    }

    public void Insert(int index, T item)
    {
        _underlyingList.Insert(index, item);
    }

    public void RemoveAt(int index)
    {
        _underlyingList.RemoveAt(index);
    }

    public override string ToString()
    {
        return _underlyingList.ToString() ?? nameof(NativeList<>);
    }

    public bool IsFixedSize => ((IList)_underlyingList).IsFixedSize;

    public T this[int index]
    {
        get => _underlyingList[index];
        set => _underlyingList[index] = value;
    }

    public static implicit operator List<T>(NativeList<T> list)
    {
        return list._underlyingList;
    }

    public static implicit operator NativeList<T>(List<T> list)
    {
        return new NativeList<T>(list);
    }
}