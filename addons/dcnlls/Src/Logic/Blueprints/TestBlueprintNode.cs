using Godot;

namespace DCNLLS.Logic.Blueprints;

public partial class TestBlueprintNode : Node
{
    [Export] public Blueprint Blueprint { get; set; }

    public override void _Ready()
    {
        Blueprint.Setup(this);
    }

    public override void _Process(double delta)
    {
        Blueprint.Process(delta);
        Blueprint.PushInputProperty("Delta", delta);
        Blueprint.PushInputEvent("Process");
    }

    public override void _PhysicsProcess(double delta)
    {
        Blueprint.PhysicsProcess(delta);
    }
}