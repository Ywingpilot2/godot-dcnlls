using System;
using System.Threading.Tasks;
using DCNLLS.Developer;
using DCNLLS.Levels.Info;
using DCNLLS.Networking.LobbyManagement;
using DCNLLS.TypeDB;
using Godot;

namespace DCNLLS.Levels;

[GlobalClass]
public partial class LoadMaster : Node
{
    [Signal]
    public delegate void LevelLoadingErrorEventHandler();
    
    [Signal]
    public delegate void LevelLoadingFinishedEventHandler();
    
    public static LoadMaster? Instance { get; private set; }
    [Export] public bool AutoLoadSelected { get; set; } = true;
    [Export] public string DefaultLevelId { get; set; } = "Frontend";
    [Export] public LoadLevelInfo? OverrideLoadInfo { get; set; }
    public required LevelManager LevelManager { get; set; } = LevelManager.Instance;
    private PackedScene? _scene;

    public override async void _Ready()
    {
        if (AutoLoadSelected)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            BeginLoad();
        }
    }

    public async void BeginLoad()
    {
        if (!TypeDatabase.HasInitialized)
            await Task.Run(TypeDatabase.Initialize);
        
        if (!IsInstanceValid(this))
            return;
        
        GC.Collect();
        GC.WaitForPendingFinalizers();

        // wait 1 frame for old level stuff to die of old age and crumble into dust hopefully
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        
        GC.Collect();
        GC.WaitForPendingFinalizers();
        
        Instance = this;
        
        SceneTree tree = GetTree();
        GetTree().Root.PropagateNotification(Lobby.CLIENT_LOAD_BEGUN);
        if (OverrideLoadInfo != null)
        {
            LevelManager.LoadedLevelInfo = OverrideLoadInfo;
        }
        
        GD.Print($"Has server loaded: {Lobby.HasServerLoaded}");

        PackedScene? scene = await Task.Run(async () => await LevelManager.LoadLevel());
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        
        if (scene == null)
        { 
            EmitSignal(SignalName.LevelLoadingError);
            scene = await LevelManager.LoadLevel(DefaultLevelId);
            if (!IsInstanceValid(this))
                return;
            
            if (scene == null)
            {
                GD.PrintErr("Default scene failed to load, exiting...");
                GetTree().Quit(3);
            }
        }
        
        _scene = scene;
    }

    public override async void _Process(double delta)
    {
        try
        {
            if (_scene != null && (Multiplayer.IsServer() || Lobby.HasServerLoaded || !LevelManager.LoadedLevelInfo.WaitForServer))
            {
                Node? node = _scene.Instantiate();
                if (node == null)
                {
                    GD.PushError("An error occured while loading the level.");
                    EmitSignal(SignalName.LevelLoadingError);
                    GetTree().Quit(3);
                    return;
                }

                foreach (PackedScene subLevel in LevelManager.LoadedSubLevels)
                {
                    node.AddChild(subLevel.Instantiate());
                }
            
                node.SetProcessMode(ProcessModeEnum.Disabled);
                GetTree().Root.CallDeferred(Node.MethodName.AddChild, node);
                SetProcess(false);
                await ToSignal(node, LevelRoot.SignalName.OnGameLoaded);
            
                node.SetProcessMode(ProcessModeEnum.Inherit);
                GetTree().CurrentScene = node;
                if (Multiplayer.IsServer())
                {
                    GD.Print("Server has been loaded");
                    Lobby.OnServerLoaded(true);
                }

                EmitSignal(SignalName.LevelLoadingFinished);
                GetParent().CallDeferred(Node.MethodName.RemoveChild, this);
                QueueFree();
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }
        catch (Exception e)
        {
            EmitSignalLevelLoadingError();
            DeveloperConsole.Print($"There has been an error while loading: {e.Message}");
            GD.PushError(e);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
            Instance = null;
    }
}