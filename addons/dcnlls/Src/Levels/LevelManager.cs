using System;
using System.Diagnostics;
using System.Threading.Tasks;
using DCNLLS.Developer;
using DCNLLS.Developer.Commands;
using DCNLLS.Levels.Info;
using Godot;
using Godot.Collections;

namespace DCNLLS.Levels;

[GlobalClass]
public partial class LevelManager : Resource
{
    public const string SETTINGS_PATH = "addons/dcnlls/levels";
    public const string LEVEL_MANAGER_PATH = $"{SETTINGS_PATH}/level_manager";
    
    public static LevelManager Instance { get; internal set; }

    static LevelManager()
    {
        if (Engine.IsEditorHint())
            return;
        
        Instance = ResourceLoader.Load<LevelManager>(ProjectSettings.GetSetting(LEVEL_MANAGER_PATH).AsString());
        foreach (LevelInfo levelInfo in Instance.LevelInfos)
        {
            LoadLevelCommand command = new LoadLevelCommand();
            command.Name = $"Load_{levelInfo.LevelId}";
            command.LevelId = levelInfo.LevelId;
            DeveloperConsole.RegisterCommand(command);
        }
    }

    public LoadLevelInfo? LoadedLevelInfo { get; set; }
    public Array<PackedScene> LoadedSubLevels { get; private set; } = new Array<PackedScene>();
    
    [Export] public Array<LevelInfo> LevelInfos { get; set; } = new Array<LevelInfo>();

    public LoadLevelInfo? LoadLevelInfo(string name, string? mode = null, uint botCount = 0, Dictionary? additionalArguments = null)
    {
        LoadedLevelInfo = new LoadLevelInfo(name, botCount, additionalArguments);
        return LoadedLevelInfo;
    }

    public LevelInfo? GetLevelInfo(string id)
    {
        foreach (LevelInfo levelInfo in LevelInfos)
        {
            if (id == levelInfo.LevelId)
                return levelInfo;
        }

        return null;
    }

    public async Task<PackedScene?> LoadLevel()
    {
        if (LoadedLevelInfo == null)
            return null;

        LevelInfo? levelInfo = GetLevelInfo(LoadedLevelInfo.LevelId);
        if (levelInfo == null)
            return null;
        
        PackedScene? scene = await LoadLevel(levelInfo);
        foreach (string subLevel in LoadedLevelInfo.SubLevels)
        {
            await LoadSublevel(subLevel);
        }
        
        return scene;
    }

    public async Task<PackedScene?> LoadLevel(string levelId)
    {
        LevelInfo? levelInfo = GetLevelInfo(levelId);
        if (levelInfo == null)
            return null;

        return await LoadLevel(levelInfo);
    }

    public async Task<PackedScene?> LoadLevel(LevelInfo levelInfo)
    {
        try
        {
            Debug.Assert(LoadMaster.Instance != null, "LoadMaster.Instance != null");
            SceneTree tree = LoadMaster.Instance.GetTree();
            
            // TODO: Consider using IgnoreDeep?
            // May 7 2025: using IgnoreDeep causes multiple levels to be loaded at once somehow
            
            // Aug 9 2025: We are now using ReplaceDeep. We don't want old gross cache staying around, so we replace it.
            // TODO: look into ERROR: Condition "g->nodes.has(p_id)" is true. For some reason ReplaceDeep causes it to happen
            // November 12 2026: We are now just using Reuse. It doesn't seem to cause any issues for tank game
            PackedScene level = await Task.Run(() => ResourceLoader.Load<PackedScene>(levelInfo.LevelScenePath));
            
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            return level;
        }
        catch (Exception e)
        {
            GD.PushError($"Loading level failed! Exception: {e.Message}\nStack trace:\n{e.StackTrace}");
        }

        return null;
    }

    public async Task LoadSublevel(string path)
    {
        LoadedSubLevels.Add(await Task.Run(() => ResourceLoader.Load<PackedScene>(path)));
    }

    public void LevelLoadingFinished()
    {
        LoadedSubLevels.Clear();
    }
}