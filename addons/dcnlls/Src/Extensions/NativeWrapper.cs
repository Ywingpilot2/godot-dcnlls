using Godot;

namespace DCNLLS.Extensions;

public partial class NativeWrapper<T> : RefCounted
{
    public readonly T Wrapped;
    
    public NativeWrapper()
    {
    }

    public NativeWrapper(T wrapped)
    {
        Wrapped = wrapped;
    }
    
    public static explicit operator NativeWrapper<T>(T value)
    {
        return new NativeWrapper<T>(value);
    }
    
    public static implicit operator T(NativeWrapper<T> value) => value.Wrapped;

    public override string ToString()
    {
        return Wrapped.ToString() ?? $"Wrapper<{typeof(T)}>";
    }
}