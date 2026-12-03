using DCNLLS.Collections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Networking.Management.Sync;

internal record RefCloneRepo
{
    public NodePath NodePath;
    public ulong InstanceId;
    public readonly NativeDictionary<StringName, RefClone> Clones = new NativeDictionary<StringName, RefClone>();

    public Variant GetValue(StringName name)
    {
        if (Clones.TryGetValue(name, out RefClone? clone))
            return clone.Value;
        
        return default;
    }

    public void SetValue(SyncRefCreationArgs args)
    {
        if (!Clones.TryGetValue(args.Name, out RefClone? clone))
        {
            clone = new RefClone
            {
                Name = args.Name,
                Value = args.DefaultValue,
                Subscribers = args.Subscribers
            };
            Clones.Add(args.Name, clone);
        }
        else
        {
            clone.Value = args.DefaultValue;
            if (args.Subscribers != null)
                clone.Subscribers = args.Subscribers;
        }
            
        if (clone.Subscribers == null)
            return;

        foreach (NodePath subscriberKey in clone.Subscribers.Duplicate().Keys)
        {
            Node? node = NUT.Instance.GetTree().Root.GetNodeOrNull(subscriberKey);
            if (node == null)
            {
                clone.Subscribers.Remove(subscriberKey);
                continue;
            }
                
            node.Call(clone.Subscribers[subscriberKey], args.DefaultValue);
        }
    }

    // to = who we are subscribing to
    // sub = who is subscribing to the clone
    // notify = the property we should update
    public void AddSubscriber(StringName to, NodePath sub, StringName notify)
    {
        if (!Clones.TryGetValue(to, out RefClone? clone))
        {
            GD.PushWarning($"You are subscribing to a repo called {to} despite it not existing yet.");
            SetValue(new SyncRefCreationArgs(NodePath, to, notify));
        }
        else
        {
            if (clone.Subscribers == null)
                clone.Subscribers = new Dictionary<NodePath, StringName>();
                
            clone.Subscribers[sub] = notify;
        }
    }
}