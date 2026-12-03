using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Comparison;

[GlobalClass]
[Tool]
public partial class CompareBoolEntity : BaseEntity
{
    [Export] public bool TriggerOnStart { get; set; }
    [Export] public bool TriggerOnPropertyChange { get; set; }
    [Export] [InputProperty] public bool Value;

    public override void _Ready()
    {
        if (TriggerOnStart)
        {
            In();
        }
    }

    public override Array<StringName> GetOutputEvents()
    {
        return ["OnTrue", "OnFalse"];
    }

    [EventInput]
    public void In()
    {
        if (Value)
            PushEvent("OnTrue");
        else
            PushEvent("OnFalse");
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Value)
        {
            Value = value.AsBool();
            if (TriggerOnPropertyChange)
            {
                In();
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}