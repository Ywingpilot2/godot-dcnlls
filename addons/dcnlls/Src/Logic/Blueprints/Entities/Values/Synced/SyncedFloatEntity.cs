using System.Diagnostics;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Synced;

[GlobalClass]
[Tool]
public partial class SyncedFloatEntity : BaseEntity
{
    public override Realm Realm
    {
        get => Realm.Server;
        set
        {
            // Do nothing, this entities realm cannot be changed
        }
    }

    [Export] [InputProperty] public float Value;

    public override void _Ready()
    {
        Debug.Assert(Multiplayer != null, "Multiplayer != null");
        
        if (Multiplayer.IsServer())
        {
            Multiplayer.PeerConnected += MultiplayerOnPeerConnected;            
        }
        
        PushPropertyUpdate(PropertyName.Value);
    }

    private void MultiplayerOnPeerConnected(long id)
    {
        CallDeferred(MethodName._SyncPeer, (int)id);
    }

    private void _SyncPeer(int id)
    {
        RpcId(id, MethodName.SyncValue, Value);
    }

#if TOOLS
    public override Realm GetPropInputRealm(StringName name)
    {
        if (name == PropertyName.Value)
            return Realm.ClientAndServer;
        
        return base.GetEventInputRealm(name);
    }

    public override Realm GetPropOutputRealm(StringName name)
    {
        if (name == "SyncedValue")
            return Realm.Client;
        
        return base.GetPropOutputRealm(name);
    }
#endif

    public override Array<StringName> GetPropertyOutputs()
    {
        Array<StringName> props = base.GetPropertyOutputs();
        props.Add("SyncedValue");
        return props;
    }

    public override Variant GetPropertyOutput(StringName property)
    {
        if (property == "SyncedValue")
            return Value;
        
        return base.GetPropertyOutput(property);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Value)
        {
            Rpc(MethodName.SyncValue, value);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    [Rpc(CallLocal = true)]
    private void SyncValue(float value)
    {
        Value = value;
        PushPropertyUpdate("SyncedValue");
    }
}