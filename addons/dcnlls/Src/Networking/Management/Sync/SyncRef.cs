using Godot;

namespace DCNLLS.Networking.Management.Sync;

public readonly record struct SyncRef<[MustBeVariant]T>
{
    private readonly NodePath _repoPath;
    private readonly StringName _cloneName;
    
    internal SyncRef(SyncRefCreationArgs args)
    {
        _repoPath = args.NodePath;
        _cloneName = args.Name;
    }
    
    public SyncRef()
    {
    }

    public T? GetValue()
    {
        RefCloneRepo? repo = NUT.Instance.GetRepo(_repoPath);
        if (repo == null)
            return default;
        
        return repo.GetValue(_cloneName).As<T>();
    }
    
    public static implicit operator T(SyncRef<T> value)
    {
        return value.GetValue();
    }

    public void SetValue(T value)
    {
        NUT.SetRepoRef(_repoPath, _cloneName, Variant.From(value));
    }

    public bool Equals(SyncRef<T>? other)
    {
        if (other.HasValue == false)
            return false;
        
        if (other.Value.GetValue() is not { } t)
            return false;
        
        return t.Equals(GetValue());
    }
}