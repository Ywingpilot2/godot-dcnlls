using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking.LobbyManagement;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Input;

[GlobalClass]
[Tool]
public abstract partial class BaseInputEntity : BaseEntity
{
    [Export] public float Cooldown { get; set; } = 0.25f;
    [Export] public ListenerKind ListeningKind { get; set; }
    [Export] public bool ConsumeInput { get; set; } = false;
    [Export] public bool IgnoreEchos { get; set; } = true;
    [Export] public bool Released { get; set; } = true;
    
    public enum ListenerKind
    {
        Input = 0,
        UnhandledInput = 1,
        //UnhandledKeyInput = 2,
        //Shortcut = 3
    }
    
    public override Array<StringName> GetOutputEvents()
    {
        return ["Out"];
    }
    
    public override void _Input(InputEvent inputEvent)
    {
        if (ListeningKind != ListenerKind.Input)
            return;
        
        CheckEvent(inputEvent);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (ListeningKind != ListenerKind.UnhandledInput)
            return;
        
        CheckEvent(inputEvent);
    }

    // protected override void _UnhandledKeyInput(InputEvent inputEvent)
    // {
    //     if (ListeningKind != ListenerKind.UnhandledKeyInput)
    //         return;
    //     
    //     CheckEvent(inputEvent);
    // }
    //
    // protected override void _ShortcutInput(InputEvent inputEvent)
    // {
    //     if (ListeningKind != ListenerKind.Shortcut)
    //         return;
    //     
    //     CheckEvent(inputEvent);
    // }

    private bool _onCooldown;
    private bool _validInput;
    private void CheckEvent(InputEvent inputEvent)
    {
        if (_onCooldown)
            return;
        
        if (IgnoreEchos && inputEvent.IsEcho())
            return;
        
        if (AttachedNode.GetViewport().IsInputHandled())
        {
            GD.Print("Ignoring input event");
        }
        
        if (!_CheckEvent(inputEvent))
            return;
        
        // we do this in order to ensure we don't respond to a press for another node
        if (Released)
        {
            if (inputEvent.IsPressed())
            {
                _validInput = true;
                return;
            }
            
            if (inputEvent.IsReleased() && !_validInput)
                return;
            
            if (inputEvent.IsReleased() && _validInput)
                _validInput = false;
        }
        
        PushEvent("Out", new EventPushInfo(new EventStack("Engine.InputEvent", "BaseInputEntity.CheckEvent"), Lobby.LocalPlayerInfo.PlayerId));
        
        if (ConsumeInput)
            AttachedNode.GetViewport().SetInputAsHandled();
        
        BeginCooldown();
    }
    
    protected abstract bool _CheckEvent(InputEvent inputEvent);
    
    private async void BeginCooldown()
    {
        if (Cooldown < 0.05f)
        {
            GD.PrintErr("Cannot have a cooldown smaller than 0.05 seconds.");
            return;
        }
        
        _onCooldown = true;
        await ToSignal(AttachedNode.GetTree().CreateTimer(Cooldown), "timeout");
        _onCooldown = false;
    }
}