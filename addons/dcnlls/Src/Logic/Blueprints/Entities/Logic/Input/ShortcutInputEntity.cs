using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Input;

[GlobalClass]
[Tool]
public partial class ShortcutInputEntity : BaseInputEntity
{
    [Export] public Shortcut? ListeningFor { get; set; }

    protected override bool _CheckEvent(InputEvent inputEvent)
    {
        if (ListeningFor == null || !ListeningFor.MatchesEvent(inputEvent))
            return false;

        return true;
    }
}