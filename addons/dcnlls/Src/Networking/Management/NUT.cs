using System.Diagnostics;
using System.Threading.Tasks;
using DCNLLS.Collections;
using DCNLLS.Extensions;
using DCNLLS.Levels;
using DCNLLS.Networking.LobbyManagement;
using DCNLLS.Networking.Management.Sync;
using Godot;
using Godot.Collections;
using CollectionExtensions = System.Collections.Generic.CollectionExtensions;

namespace DCNLLS.Networking.Management;

[GlobalClass]
public partial class NUT : Node, ILoadActor
{
    public static NUT? Instance { get; private set; }
    private bool _recievingFromServer;

    public override void _EnterTree()
    {
        AddToGroup(LevelRoot.LoadGroupName);
    }

    public override void _Ready()
    {
        Instance = this;
        Multiplayer.PeerConnected += MultiplayerOnPeerConnected;
    }

    private void MultiplayerOnPeerConnected(long id)
    {
        if (!Multiplayer.IsServer())
            return;
        
        RpcId((int)id, MethodName.StartServerLoad, true);
        
        Array<Dictionary> cereals = new Array<Dictionary>();
        foreach (RefCloneRepo repo in _cloneRepos.Values)
        {
            foreach (RefClone value in repo.Clones.Values)
            {
                SyncRefCreationArgs args = new SyncRefCreationArgs(repo.NodePath, value.Name, value.Value)
                {
                    Subscribers = value.Subscribers
                };
                
                cereals.Add(args.Serialize());
            }
        }
        
        RpcId((int)id, MethodName.LoadSyncRefFromServer, cereals);
        RpcId((int)id, MethodName.StartServerLoad, false);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
        {
            Instance = null;
        }
    }

    #region Sync Refs
    
    private NativeDictionary<NodePath, RefCloneRepo> _cloneRepos = new NativeDictionary<NodePath, RefCloneRepo>();

    public static SyncRef<T> GetRef<[MustBeVariant] T>(SyncRefCreationArgs args)
    {
        if (Instance == null)
            return new SyncRef<T>(args);
        
        return Instance.CreateSyncRef<T>(args);
    }

    public static SyncRef<T> GetRef<[MustBeVariant] T>(Node node, StringName name, T defaultValue)
    {
        Debug.Assert(node.IsInsideTree());
        SyncRefCreationArgs args = new SyncRefCreationArgs(node.GetPath(), name, Variant.From(defaultValue));
        return GetRef<T>(args);
    }

    public static SyncRef<T> GetRef<[MustBeVariant] T>(Node node, StringName name, bool subscribe = false)
    {
        Debug.Assert(node.IsInsideTree());
        SyncRefCreationArgs args = new SyncRefCreationArgs(node.GetPath(), name);
        if (subscribe)
        {
            args.Subscribers = new Dictionary<NodePath, StringName>()
            {
                {node.GetPath(), name}
            };
        }
        return GetRef<T>(args);
    }

    private SyncRef<T> CreateSyncRef<[MustBeVariant] T>(SyncRefCreationArgs args)
    {
        RefCloneRepo? cloneRepo = GetRepo(args.NodePath);
        SyncRef<T> syncRef = new SyncRef<T>(args);
        if (cloneRepo != null && cloneRepo.Clones.ContainsKey(args.Name))
        {
            return syncRef;
        }
        
        if (Multiplayer.IsServer())
            Rpc(MethodName.InstantiateRefRepo, args.Serialize());
        
        return syncRef;
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void InstantiateRefRepo(Dictionary cereal)
    {
        SyncRefCreationArgs args = new SyncRefCreationArgs();
        args.Deserialize(cereal);
        if (!args.Validate())
        {
            GD.PrintErr($"Invalid SyncRefCreationArgs recieved on {Multiplayer.GetUniqueId()}");
            return;
        }
        
        RefCloneRepo cloneRepo;
        if (!_cloneRepos.TryGetValue(args.NodePath!, out cloneRepo))
        {
            cloneRepo = new RefCloneRepo();
            cloneRepo.NodePath = args.NodePath;
            Node? node = GetTree().Root.GetNode(cloneRepo.NodePath);
            if (node != null)
                cloneRepo.InstanceId = node.GetInstanceId();
            
            _cloneRepos.Add(args.NodePath!, cloneRepo);
        }
        
        cloneRepo.SetValue(args);
    }
    
    internal static void DestroyRef(NodePath path, StringName name)
    {
        if (Instance == null)
            return;
        
        if (!Instance.Multiplayer.IsServer())
            return;
        
        Instance.Rpc(MethodName._DestroyRef, path, name);
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void _DestroyRef(NodePath path, StringName name)
    {
        if (!_cloneRepos.TryGetValue(path, out RefCloneRepo? repo))
            return;

        repo.Clones.Remove(name);
        if (repo.Clones.Count == 0)
        {
            _cloneRepos.Remove(path);
        }
    }

    internal RefCloneRepo? GetRepo(NodePath path)
    {
        return CollectionExtensions.GetValueOrDefault(_cloneRepos, path);
    }

    internal static bool SetRepoRef(NodePath path, StringName name, Variant value)
    {
        if (Instance == null)
            return false;
        
        if (!Instance._cloneRepos.ContainsKey(path))
            return false;
        
        if (!Instance.Multiplayer.IsServer())
            return false;
        
        Error error = Instance.Rpc(MethodName._SetRepoRef, path, name, value);
        return error == Error.Ok;
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void _SetRepoRef(NodePath path, StringName name, Variant value)
    {
        if (!_cloneRepos.TryGetValue(path, out RefCloneRepo? repo))
            return;

        repo.SetValue(new SyncRefCreationArgs(path, name, value));
    }

    #endregion

    #region Loading

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void StartServerLoad(bool start)
    {
        _recievingFromServer = start;
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void LoadSyncRefFromServer(Array<Dictionary> cereals)
    {
        foreach (Dictionary cereal in cereals)
        {
            SyncRefCreationArgs args = new SyncRefCreationArgs();
            args.Deserialize(cereal);
            if (!args.Validate())
                return;

            if (_cloneRepos.TryGetValue(args.NodePath, out RefCloneRepo? repo))
            {
                if (repo.Clones.ContainsKey(args.Name))
                    return;
            }
        
            InstantiateRefRepo(cereal);
        }
    }

    public async Task<Error> Load()
    {
        Array<NodePath> invalidPaths = new Array<NodePath>(); 
        foreach (NodePath path in _cloneRepos.Keys)
        {
            RefCloneRepo repo = _cloneRepos[path];
            if (!IsInstanceIdValid(repo.InstanceId))
                invalidPaths.Add(path);
        }

        foreach (NodePath path in invalidPaths)
        {
            _cloneRepos.Remove(path);
        }
        
        if (!Lobby.IsNetworkConnected() || Multiplayer.IsServer())
        {
            return Error.Ok;
        }

        while (_recievingFromServer)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        
        return Error.Ok;
    }

    #endregion
}