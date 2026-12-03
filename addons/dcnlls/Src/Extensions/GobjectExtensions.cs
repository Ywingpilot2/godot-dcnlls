using System;
using System.Runtime.CompilerServices;
using Godot;

namespace DCNLLS.Extensions;

public static class GobjectExtensions
{
    /// <summary>
    /// Uses a deferred call if we aren't on the main thread, otherwise calls the method directly.
    /// </summary>
    /// <param name="gobject">Self</param>
    /// <param name="method">The name method to call</param>
    /// <param name="args">The arguments to pass to the method</param>
    /// <returns>The result of the call if we are on the main thread, otherwise null</returns>
    public static Variant CallThreadSafe(this GodotObject gobject, StringName method, params Variant[] args)
    {
        if (OS.GetMainThreadId() == OS.GetThreadCallerId())
            return gobject.Call(method, args);
        
        return gobject.CallDeferred(method, args);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static object? As(this Variant variant, Type type)
    {
        return type.Name switch
        {
            "Boolean" => variant.AsBool(),
            "Byte" => variant.AsByte(),
            "SByte" => variant.AsSByte(),
            "Int16" => variant.AsInt16(),
            "Int32" => variant.AsInt32(),
            "Int64" => variant.AsInt64(),
            "UInt16" => variant.AsUInt16(),
            "UInt32" => variant.AsUInt32(),
            "UInt64" => variant.AsUInt64(),
            "Single" => variant.AsSingle(),
            "Double" => variant.AsDouble(),
            "String" => variant.AsString(),
            "Vector2" => variant.AsVector2(),
            "Vector2I" => variant.AsVector2I(),
            "Vector3" => variant.AsVector3(),
            "Vector3I" => variant.AsVector3I(),
            "Vector4" => variant.AsVector4(),
            "Vector4I" => variant.AsVector4I(),
            "Quaternion" => variant.AsQuaternion(),
            "Color" => variant.AsColor(),
            "Rect2" => variant.AsRect2(),
            "Rect2I" => variant.AsRect2I(),
            "Transform2D" => variant.AsTransform2D(),
            "Transform3D" => variant.AsTransform3D(),
            "Plane" => variant.AsPlane(),
            "Aabb" => variant.AsAabb(),
            "Projection" => variant.AsProjection(),
            "StringName" => variant.AsStringName(),
            "NodePath" => variant.AsNodePath(),
            "Rid" => variant.AsRid(),
            "Object" => variant.AsGodotObject(),
            "Callable" => variant.AsCallable(),
            "Signal" => variant.AsSignal(),
            "Dictionary" => variant.AsGodotDictionary(),
            "Array" => variant.AsGodotArray(),
            _ => null
        };
    }
}