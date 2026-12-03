using System.Diagnostics;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class SignalListenerEntity : BaseEntity
{
    [Export] public StringName Signal { get; set; }

    [Export]
    public bool UseSelf
    {
        get => _useSelf;
        set
        {
            _useSelf = value;
            EmitChanged();
        }
    }

    public override Array<StringName> GetOutputEvents()
    {
        return ["Out"];
    }

    public override Array<StringName> GetPropertyInputs()
    {
        if (UseSelf)
            return [];
        
        return ["Gobject"];
    }

    private WeakRef? _previous;
    private bool _useSelf;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == "Gobject")
        {
            Debug.Assert(value.VariantType == Variant.Type.Object, "value.VariantType == Variant.Type.Object", "Only objects have signals, therefore an object must be passed");

            GodotObject gobject = value.AsGodotObject();
            if (_previous != null && _previous.GetRef().VariantType == Variant.Type.Object)
            {
                _previous.GetRef().AsGodotObject().Disconnect(Signal, Callable.From(OnSignal));
            }
            
            _previous = WeakRef(gobject);
            gobject.Connect(Signal, Callable.From(OnSignal));
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    public void OnSignal()
    {
        PushEvent("Out", new EventPushInfo());
    }
}