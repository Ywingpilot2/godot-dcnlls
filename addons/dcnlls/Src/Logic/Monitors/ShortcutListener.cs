using Godot;

namespace DCNLLS.Logic.Monitors;

/// <summary>
/// Listens for the specified <see cref="Shortcut"/> is triggered in a variety of contexts, and can consume said input.
/// </summary>
[GlobalClass]
public partial class ShortcutListener : InputListener
{
    [Export] public Shortcut? ListeningFor { get; set; }

    protected override bool _CheckEvent(InputEvent inputEvent)
    {
        if (ListeningFor == null || !ListeningFor.MatchesEvent(inputEvent))
            return false;

        return true;
    }
}