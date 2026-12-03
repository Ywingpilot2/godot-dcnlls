using DCNLLS.Collections;
using Godot;

namespace DCNLLS.Developer;

public partial class DebugTextLabel : Label
{
    public bool AutoClearDebugText = true;
    public Node3D? AttachTo { get; set; }
    public readonly NativeList<string> QueuedText = new NativeList<string>();

    public override void _Ready()
    {
        ProcessPriority = int.MinValue;
        ProcessPhysicsPriority = int.MinValue;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Process(double delta)
    {
        if (AttachTo == null || !IsInstanceValid(AttachTo))
        {
            QueueFree();
            return;
        }
        
        Camera3D? camera = AttachTo.GetViewport().GetCamera3D();
        if (camera == null)
        {
            Hide();
            return;
        }
        
        Visible = !camera.IsPositionBehind(AttachTo.GlobalPosition);
        Vector2 pos = camera.UnprojectPosition(AttachTo.GlobalPosition);
        Vector2 offset = Size * 0.5f;
        Position = pos - offset;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!AutoClearDebugText)
            return;
        
        Text = "";
        foreach (string s in QueuedText)
        {
            Text += s;
        }
        
        QueuedText.Clear();
    }
}