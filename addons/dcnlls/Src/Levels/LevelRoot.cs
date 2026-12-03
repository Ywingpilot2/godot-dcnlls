using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DCNLLS.Developer;
using DCNLLS.Levels.Bundles;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Levels;

[GlobalClass]
public partial class LevelRoot : Node
{
    public const int LEVEL_LOADED_NOTIFICATION = 4999;
    public const int NOTIFICATION_AI_LOOP = 5000;
    public const int NOTIFICATION_LOGIC_LOOP = 5001;
    public const int NOTIFICATION_MODE_LOOP = 5002;
    public const int NOTIFICATION_VEHICLE_LOOP = 5003;
    public const int NOTIFICATION_EFFECTS_LOOP = 5004;
    public const int NOTIFICATION_FIXED_COMPONENTS_LOOP = 5005;
    public const int NOTIFICATION_PROCESS_COMPONENTS_LOOP = 5006;
    
    public static readonly StringName LoadGroupName = "LoadDelayRequired";

    [Export(PropertyHint.FilePath, "*.tres")] public string BundlePath { get; set; } = "Res://";
    
    public ResourceBundle? LevelBundle { get; set; }
    public LevelManager LevelManager { get; private set; } = LevelManager.Instance;
    public static LevelRoot? Instance { get; private set; }
    public static bool LevelLoaded { get; private set; }
    
    [Signal]
    public delegate void OnGameLoadedEventHandler();
    
    public override async void _Ready()
    {
        GD.Print($"LevelRoot ready for {Lobby.LocalPlayerInfo}");
        LevelLoaded = false;
        Instance = this;
        
        if (Multiplayer.IsServer() && LevelManager.LoadedLevelInfo != null)
        {
            Lobby.BotCount = LevelManager.LoadedLevelInfo.BotCount;
        }
        
        LevelManager.LevelLoadingFinished();
        Lobby.Instance.RpcId(1, Lobby.MethodName.PlayerLoaded);
        
        DeveloperConsole.PrintInfo($"Finished loading {LevelManager.LoadedLevelInfo} scene, now setting up ILoadActors...");
        List<Task<Error>> loadTasks = new List<Task<Error>>();
        loadTasks.Add(Task.Run(() =>
        {
            if (ResourceLoader.Exists(BundlePath))
                LevelBundle = ResourceLoader.Load<ResourceBundle>(BundlePath, cacheMode:ResourceLoader.CacheMode.ReplaceDeep);
            
            return Error.Ok;
        }));
        
        foreach (Node node in GetTree().GetNodesInGroup(LoadGroupName))
        {
            if (node is ILoadActor actor)
            {
                loadTasks.Add(actor.Load());
            }
        }
        
        loadTasks.Add(Task.Run(() =>
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            return Error.Ok;
        }));

        for (int i = 0; i < loadTasks.Count; i++)
        {
            Task<Error> loadTask = loadTasks[i];
            Error error = await loadTask;
            if (error != Error.Ok)
            {
                return;
            }
        }

        DeveloperConsole.PrintDebug("All load tasks finished");
        DeveloperConsole.RegisterCommand(Callable.From<bool>(PrintLevelTree), this);
        
        LevelLoaded = true;
        GetTree().Root.PropagateNotification(LEVEL_LOADED_NOTIFICATION);
        EmitSignalOnGameLoaded();
    }

    private void PrintLevelTree(bool pretty = true)
    {
        if (pretty)
            PrintTreePretty();
        else
            PrintTree();
    }

    public override void _Process(double delta)
    {
        foreach (Node node in GetTree().GetNodesInGroup("EffectsLoop"))
        {
            try
            {
                if (node is ILoopActor actor)
                    actor.EffectsLoop(delta);
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }

        foreach (Node node in GetTree().GetNodesInGroup("ComponentLoop"))
        {
            try
            {
                if (node is ILoopActor actor)
                    actor.ComponentProcessLoop(delta);
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        foreach (Node node in GetTree().GetNodesInGroup("AiLoop"))
        {
            try
            {
                if (node is ILoopActor actor)
                    actor.AiLoop(delta);
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }

        foreach (Node node in GetTree().GetNodesInGroup("LogicLoop"))
        {
            try
            {
                if (node is ILoopActor actor)
                    actor.LogicLoop(delta);
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }

        foreach (Node node in GetTree().GetNodesInGroup("ModeLoop"))
        {
            try
            {
                if (node is ILoopActor actor)
                    actor.ModeLoop(delta);
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }

        foreach (Node node in GetTree().GetNodesInGroup("VehicleLoop"))
        {
            try
            {
                if (node is ILoopActor actor)
                    actor.VehicleLoop(delta);
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }

        foreach (Node node in GetTree().GetNodesInGroup("ComponentLoop"))
        {
            try
            {
                if (node is ILoopActor actor)
                    actor.ComponentFixedLoop(delta);
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }
    }

    public override void _ExitTree()
    {
        LevelBundle?.Dispose();
        LevelBundle = null;
    }
}