using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Input;

[GlobalClass]
[Tool]
public partial class ActionInputEntity : BaseInputEntity
{
    [Export] public StringName ActionName { get; set; } = "UI_Enter";
    
    protected override bool _CheckEvent(InputEvent inputEvent)
    {
        if (inputEvent.IsAction(ActionName))
            return true;

        return false;
    }
}