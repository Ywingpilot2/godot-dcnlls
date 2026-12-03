using System;
using System.Linq;
using Godot;
using Godot.Collections;
using Array = Godot.Collections.Array;

namespace DCNLLS.Networking.Registry;

[GlobalClass]
[Tool]
public partial class NetworkRegistry : Node
{
    public Dictionary<uint, WeakRef> Objects { get; set; } = new Dictionary<uint, WeakRef>();
    
    public override void _EnterTree()
    {
        if (GetNodeOrNull("%NetworkRegistry") != null && GetNodeOrNull("%NetworkRegistry") != this)
        {
            GD.PrintErr("This scene already has a NetworkRegistry node");
            return;
        }
        
        Name = "NetworkRegistry";
        UniqueNameInOwner = true;
        if (Engine.IsEditorHint())
            return;
        
        foreach (uint resource in Objects.Keys.ToList())
        {
            WeakRef weakRef = Objects[resource];
            if (weakRef.GetRef().Obj == null)
            {
                Objects.Remove(resource);
                continue;
            }
            
            weakRef.GetRef().As<NetworkedResource>().NetReg = this;
        }
    }

    public Error SendRpc(int peer, uint resource, StringName method, Array args)
    {
        if (!Objects.ContainsKey(resource))
        {
            GD.PushError($"Cannot find resource with id {resource}");
            return Error.DoesNotExist;
        }
        
        WeakRef resRef = Objects[resource];
        if (resRef.GetRef().Obj == null)
        {
            Objects.Remove(resource);
            return Error.DoesNotExist;
        }
        
        NetworkedResource res = resRef.GetRef().As<NetworkedResource>();
        Dictionary? config = res.GetRpcConfig(method);
        if (config == null)
            return Error.MethodNotFound;

        if (peer == Multiplayer.GetUniqueId() && !config["call_local"].AsBool())
        {
            GD.PushError($"Cannot call method {method} to {res} because the methods config forbids it");
            return Error.Unauthorized;
        }
        
        MultiplayerApi.RpcMode mode = (MultiplayerApi.RpcMode)config["rpc_mode"].AsInt64();
        if (mode == MultiplayerApi.RpcMode.Disabled ||
            (mode == MultiplayerApi.RpcMode.Authority && Multiplayer.GetUniqueId() != 1))
        {
            GD.PushError($"The rpc config of {method} on {res} forbids it from being called here");
            return Error.Unauthorized;
        }

        if (config["transfer_mode"].AsUInt64() == (long)MultiplayerPeer.TransferModeEnum.Reliable)
        {
            RpcId(peer, MethodName.ReceiveRpcReliable, resource, method, args);
            return Error.Ok;
        }
        else
        {
            RpcId(peer, MethodName.ReceiveRpcUnreliable, resource, method, args);
            return Error.Ok;
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable, CallLocal = true)]
    private void ReceiveRpcUnreliable(uint resource, StringName method, Array args)
    {
        ProcessRpc(resource, method, args);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable, CallLocal = true)]
    private void ReceiveRpcReliable(uint resource, StringName method, Array args)
    {
        ProcessRpc(resource, method, args);
    }

    private void ProcessRpc(uint resource, StringName method, Array args)
    {
        if (!Objects.ContainsKey(resource))
        {
            GD.PushError($"Received invalid rpc for resource with id {resource} and method called {method}");
            return;
        }
        
        WeakRef resRef = Objects[resource];
        if (resRef.GetRef().Obj == null)
            return;
        
        NetworkedResource res = resRef.GetRef().As<NetworkedResource>();
        Dictionary? config = res.GetRpcConfig(method);
        if (config == null)
            return;
        
        if (Multiplayer.GetRemoteSenderId() != 1 || config["rpc_mode"].AsInt64() == (long)MultiplayerApi.RpcMode.AnyPeer)
            return;
        
        res.Callv(method, args);
    }

    public void RegisterAsset(NetworkedResource resource)
    {
        if (resource.NetReg != null && resource.NetReg != this)
        {
            throw new InvalidOperationException("Resource has already been registered to another NetworkRegistry");
        }
        
        WeakRef? resRef = WeakRef(resource);
        if (resRef == null)
            return;
        
        Objects[resource.Identifier] = resRef;
        resource.NetReg = this;
    }

    public void UnregisterAsset(NetworkedResource resource)
    {
        Objects.Remove(resource.Identifier);
        if (resource.NetReg == this)
            resource.NetReg = null;
    }

    public NetworkedResource? GetRes(uint identifier)
    {
        if (!Objects.TryGetValue(identifier, out WeakRef? weakRef))
            return null;

        return weakRef.GetRef().Obj as NetworkedResource;
    }
}