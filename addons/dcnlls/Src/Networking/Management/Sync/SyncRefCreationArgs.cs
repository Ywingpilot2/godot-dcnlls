using DCNLLS.IO.Attributes;
using Godot;
using Godot.Collections;

namespace DCNLLS.Networking.Management.Sync;

public record SyncRefCreationArgs(NodePath nodePath, StringName name, Variant defaultValue = default) : INetSerializable
{
    [Serialized] public NodePath NodePath = nodePath;
    [Serialized] public StringName Name = name;
    [Serialized] public Variant DefaultValue = defaultValue;
    [Serialized] public Dictionary<NodePath, StringName>? Subscribers;

    internal SyncRefCreationArgs() : this(new NodePath(), "none")
    {
    }

    public SyncRefCreationArgs(NodePath nodePath, StringName name, StringName subscriber,
        Variant defaultValue = default) : this(nodePath, name, defaultValue)
    {
        Subscribers = new Dictionary<NodePath, StringName> { { nodePath, subscriber } };
    }

    internal bool Validate()
    {
        // in case of error during transfer
        return NodePath != null && Name != null;
    }

    public Dictionary NetworkSerialize()
    {
        Dictionary dictionary = new Dictionary();
        dictionary.Add(nameof(NodePath), NodePath);
        dictionary.Add(nameof(Name), Name);
        dictionary.Add(nameof(DefaultValue), DefaultValue);
        if (Subscribers != null)
            dictionary.Add(nameof(Subscribers), Subscribers);
        return dictionary;
    }

    public void NetworkDeserialize(Dictionary dictionary)
    {
        if (dictionary.TryGetValue(nameof(NodePath), out Variant value))
            NodePath = value.As<NodePath>();
        
        if (dictionary.TryGetValue(nameof(Name), out value))
            Name = value.As<StringName>();

        if (dictionary.TryGetValue(nameof(DefaultValue), out value))
            DefaultValue = value;
        
        if (dictionary.TryGetValue(nameof(Subscribers), out value))
            Subscribers = value.AsGodotDictionary<NodePath, StringName>();
    }
}