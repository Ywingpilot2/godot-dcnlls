using Godot;

namespace DCNLLS.Logic.Monitors;

[GlobalClass]
public abstract partial class InputListener : Node
{
    [Signal]
    public delegate void OnInputTriggeredEventHandler();
    
    [Signal]
    public delegate void OnConditionFailedEventHandler();
    
    [Export] public float Cooldown { get; set; } = 0.25f;
    [Export] public ListenerKind ListeningKind { get; set; }
    [Export] public bool ConsumeInput { get; set; } = false;
    [Export] public bool IgnoreEchos { get; set; } = true;
    [Export] public bool Released { get; set; } = true;
    
    public enum ListenerKind
    {
        Input = 0,
        UnhandledInput = 1,
        UnhandledKeyInput = 2,
        Shortcut = 3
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

    public override void _UnhandledKeyInput(InputEvent inputEvent)
    {
        if (ListeningKind != ListenerKind.UnhandledKeyInput)
            return;
        
        CheckEvent(inputEvent);
    }
    
    public override void _ShortcutInput(InputEvent inputEvent)
    {
        if (ListeningKind != ListenerKind.Shortcut)
            return;
        
        CheckEvent(inputEvent);
    }

    private bool _onCooldown;
    private bool _validInput;
    private void CheckEvent(InputEvent inputEvent)
    {
        if (_onCooldown)
            return;
        
        if (IgnoreEchos && inputEvent.IsEcho())
            return;
        
        if (GetViewport().IsInputHandled())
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
        
        EmitSignal(SignalName.OnInputTriggered);
        
        if (ConsumeInput)
            GetViewport().SetInputAsHandled();
        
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
        await ToSignal(GetTree().CreateTimer(Cooldown), "timeout");
        _onCooldown = false;
    }
}