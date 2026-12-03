using Godot;
using Godot.Collections;

namespace DCNLLS.Networking.Management.Sync;

internal record RefClone
{
    public StringName Name;
    public Variant Value;
    public Dictionary<NodePath, StringName>? Subscribers;
}