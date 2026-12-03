using Godot;

namespace DCNLLS.Logic.Monitors;

[GlobalClass]
public partial class ActionListener : InputListener
{
    [Export] public StringName ActionName { get; set; } = "UI_Enter";
    
    protected override bool _CheckEvent(InputEvent inputEvent)
    {
        if (inputEvent.IsAction(ActionName))
            return true;

        return false;
    }
}