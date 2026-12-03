using Godot;

namespace DCNLLS.Levels.Info;

[GlobalClass]
public partial class LevelInfo : Resource
{
    [Export] public string LevelId { get; set; } = "Level";
    [Export] public string LevelName { get; set; } = "Level";
    [Export] public string LevelDescription { get; set; } = "";
    [Export(PropertyHint.File, "*.tscn")] public string LevelScenePath { get; set; } = "";
}