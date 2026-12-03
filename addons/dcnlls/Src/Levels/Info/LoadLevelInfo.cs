using DCNLLS.Networking;
using Godot;
using Godot.Collections;

namespace DCNLLS.Levels.Info;

[GlobalClass]
public partial class LoadLevelInfo : Resource, INetSerializable
{
    [Export] public string LevelId { get; private set; } = "";
    [Export(PropertyHint.File, "*.tscn")] public string[] SubLevels { get; set; } = [];
    [Export] public bool WaitForServer { get; set; } = true;
    [Export] public Dictionary AdditionalArguments { get; set; } = new Dictionary();
    [Export] public uint BotCount { get; set; }

    public Dictionary NetworkSerialize()
    {
        Dictionary dictionary = new Dictionary();
        dictionary.Add(nameof(LevelId), LevelId);
        dictionary.Add(nameof(BotCount), BotCount);
        dictionary.Add(nameof(AdditionalArguments), AdditionalArguments);
        dictionary.Add(nameof(WaitForServer), WaitForServer);
        dictionary.Add(nameof(SubLevels), SubLevels);
        return dictionary;
    }

    public void NetworkDeserialize(Dictionary dictionary)
    {
        if (dictionary.TryGetValue(nameof(LevelId), out Variant value))
            LevelId = (string)value;
        
        if (dictionary.TryGetValue(nameof(BotCount), out value))
            BotCount = (uint)value;
        
        if (dictionary.TryGetValue(nameof(AdditionalArguments), out value))
            AdditionalArguments = (Dictionary)value;
        
        if (dictionary.TryGetValue(nameof(WaitForServer), out value))
            WaitForServer = (bool)value;
        
        if (dictionary.TryGetValue(nameof(SubLevels), out value))
            SubLevels = value.AsStringArray();
    }
    
    public LoadLevelInfo() { }

    public LoadLevelInfo(string levelId, uint botCount = 0, Dictionary? additionalArguments = null)
    {
        LevelId = levelId;
        if (additionalArguments != null)
            AdditionalArguments = additionalArguments;
        BotCount = botCount;
    }

    public override bool Equals(object? obj)
    {
        if (obj is not LoadLevelInfo loadLevelInfo)
            return false;

        if (LevelId == loadLevelInfo.LevelId)
            return true;
        
        return false;
    }

    public override string ToString()
    {
        return $"{LevelId}";
    }
}