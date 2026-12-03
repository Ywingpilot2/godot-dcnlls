using DCNLLS.Developer;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.NodeHandling;

[GlobalClass]
[Tool]
public partial class SignalListenerEntity : BaseEntity
{
    [Export]
    public StringName Signal
    {
        get => _signal;
        set
        {
            _signal = value;
            EmitChanged();
        }
    }

    [InputProperty] public GodotObject? Gobject;
    private StringName _signal = "";

    public override Array<StringName> GetOutputEvents()
    {
        if (string.IsNullOrEmpty(Signal))
            return [];
        
        return [$"On{Signal}"];
    }

    public override void _Ready()
    {
        if (AttachedNode.HasSignal(Signal))
            Update();
    }

    private void Update()
    {
        GodotObject? gobject = Gobject;
        if (gobject == null)
        {
            gobject = AttachedNode;
        }
        
        if (!gobject.HasSignal(Signal))
        {
            DeveloperConsole.PrintWarning("Cannot find signal: " + Signal);
        }
        else
        {
            gobject.Connect(Signal, Callable.From(Action));
        }
    }

    private void Action()
    {
        PushEvent($"On{Signal}", new EventPushInfo());
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Gobject)
        {
            if (Gobject != null && Gobject.HasSignal(Signal) && Gobject.IsConnected(Signal, Callable.From(Action)))
            {
                Gobject.Disconnect(Signal, Callable.From(Action));
            }
            
            Update();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}