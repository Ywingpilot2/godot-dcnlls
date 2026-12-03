using DCNLLS.IO.Attributes;
using Godot;

namespace DCNLLS.ProfileOptions;

[GlobalClass]
public partial class DisplayProfileOptions : BaseProfileOptions
{
    public override string ProfileName => "Display";
    [Serialized] [Export] public Window.ModeEnum WindowMode = Window.ModeEnum.ExclusiveFullscreen;
    [Serialized] [Export] public Vector2I Resolution = new Vector2I(1920, 1024);
    [Serialized] [Export] public DisplayServer.VSyncMode VSync;
    [Serialized] public int DisplayScreen = DisplayServer.GetPrimaryScreen();

    public override void Apply()
    {
        base.Apply();
        Window viewport = ProfileOptionsManager.Instance.GetTree().Root;
        int defaultSize = ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32();
        
        float guiScale = Resolution.X / (float)defaultSize;
        viewport.ContentScaleFactor = guiScale;
        viewport.ContentScaleSize = Resolution;
        
        viewport.Mode = WindowMode;
        DisplayServer.WindowSetVsyncMode(VSync);
        viewport.CurrentScreen = 0;
    }
}