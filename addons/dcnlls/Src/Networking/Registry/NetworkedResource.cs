using System.Collections.Generic;
using System.Reflection;
using DCNLLS.Collections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Networking.Registry;

[GlobalClass]
[Tool]
public partial class NetworkedResource : Resource
{
    [Export]
    public uint Identifier
    {
        get;
        set
        {
            if (value == 0)
                field = GD.Randi();
            else
                field = value;
        }
    } = GD.Randi();
    public NetworkRegistry? NetReg { get; set; }

    public MultiplayerApi? Multiplayer
    {
        get
        {
            if (NetReg == null || !IsInstanceValid(NetReg))
                return null;
            
            return NetReg.Multiplayer;
        }
    }
    
    private readonly NativeDictionary<StringName, Dictionary> _rpcAttriCache = new NativeDictionary<StringName, Dictionary>();
    private bool _hasGeneratedCache = false;

    public NetworkedResource()
    {
        // If this resource has been duplicated we dont want to generate cache again since we already have a cache
        if (!Engine.IsEditorHint())
        {
            if (!_hasGeneratedCache)
            {
                foreach (MethodInfo method in GetType().GetRuntimeMethods())
                {
                    if (_rpcAttriCache.ContainsKey(method.Name))
                        continue;
                
                    RpcAttribute? attribute = method.GetCustomAttribute<RpcAttribute>();
                    if (attribute == null)
                        continue;
            
                    _rpcAttriCache.Add(new StringName(method.Name), new Dictionary
                    {
                        {"rpc_mode", (long)attribute.Mode},
                        {"transfer_mode", (long)attribute.TransferMode},
                        {"channel", attribute.TransferChannel},
                        {"call_local", attribute.CallLocal}
                    });
                }
            
                _hasGeneratedCache = true;
            }
        }
    }

    public Dictionary? GetRpcConfig(StringName method)
    {
        return _rpcAttriCache.GetValueOrDefault(method);
    }

    public Error Rpc(StringName methodName, params Variant[] args)
    {
        if (OS.GetThreadCallerId() != OS.GetMainThreadId())
            return CallDeferred(MethodName._Rpc, methodName, new Array(args)).As<Error>();
        
        return _Rpc(methodName, new Array(args));
    }

    private Error _Rpc(StringName methodName, Array array)
    {
        if (GetRpcError(methodName) != Error.Ok)
            return GetRpcError(methodName);
        
        Error error = Error.Ok;
        if (GetMethodCallLocal(methodName))
            error = SendRpc(Multiplayer!.GetUniqueId(), methodName, array);

        foreach (int peer in Multiplayer!.GetPeers())
        {
            Error subError = SendRpc(peer, methodName, array);
            if (error == Error.Ok)
                error = subError;
        }
        
        return error;
    }

    public Error RpcId(int peerId, StringName methodName, params Variant[] args)
    {
        if (OS.GetMainThreadId() != OS.GetThreadCallerId())
            return CallDeferred(MethodName._RpcId, peerId, methodName, new Array(args)).As<Error>();
        
        return _RpcId(peerId, methodName, new Array(args));
    }

    private Error _RpcId(int peerId, StringName methodName, Array array)
    {
        if (GetRpcError(methodName) != Error.Ok)
            return GetRpcError(methodName);
        
        Error error = SendRpc(peerId, methodName, array);
        
        return error;
    }

    private Error SendRpc(int peerId, StringName methodName, Array array)
    {
        if (NetReg == null)
        {
            GD.PushError($"CRITICAL: Network Registry was missing for {GetPath()}!");
            return Error.DoesNotExist;
        }
        
        return NetReg!.SendRpc(peerId, Identifier, methodName, array);
    }
    
    private bool GetMethodCallLocal(StringName methodName)
    {
        if (!_rpcAttriCache.TryGetValue(methodName, out Dictionary? value))
            return false;
        
        Dictionary dictionary = (Dictionary)value;
        return dictionary["call_local"].AsBool();
    }
    
    private Error GetRpcError(StringName methodName)
    {
        if (Multiplayer == null || NetReg == null)
            return Error.Unconfigured;
        
        if (GetRpcConfig(methodName) == null)
            return Error.MethodNotFound;
        
        Dictionary dictionary = GetRpcConfig(methodName)!;
        long mode = dictionary["rpc_mode"].AsInt64();
        switch ((MultiplayerApi.RpcMode)mode)
        {
            case MultiplayerApi.RpcMode.Disabled:
            case MultiplayerApi.RpcMode.Authority when Multiplayer.GetUniqueId() != 1:
                return Error.Unauthorized;
        }
        
        return Error.Ok;
    }

    public override void _SetupLocalToScene()
    {
        if (Engine.IsEditorHint())
            return;
        
        NetReg = null;
        NetReg = GetLocalScene().GetNodeOrNull<NetworkRegistry>("%NetworkRegistry");
        NetReg.RegisterAsset(this);
    }
}