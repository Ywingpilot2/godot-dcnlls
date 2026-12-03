using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Comparison;

[GlobalClass]
[Tool]
public partial class CompareIntEntity : BaseEntity
{
    [Export] public bool TriggerOnStart { get; set; }
    [Export] public bool TriggerOnPropertyChange { get; set; }
    [Export] [InputProperty] public int A;
    [Export] [InputProperty] public int B;

    public override void _Ready()
    {
        if (TriggerOnStart)
        {
            In(new EventPushInfo());
        }
    }

    public override Array<StringName> GetOutputEvents()
    {
        return ["A=B", "A!=B", "A>=B", "A<=B", "A>B", "A<B"];
    }

    [EventInput]
    public void In(EventPushInfo pushInfo)
    {
        if (A == B)
            PushEvent("A=B", pushInfo);
        else
        {
            PushEvent("A!=B", pushInfo);
            if (A >= B)
                PushEvent("A>=B", pushInfo);
            
            if (A <= B)
                PushEvent("A<=B", pushInfo);
            
            if (A > B)
                PushEvent("A>B", pushInfo);
            
            if (A < B)
                PushEvent("A<B", pushInfo);
        }
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.A)
        {
            A = value.AsInt32();
            if (TriggerOnPropertyChange)
            {
                In(new EventPushInfo());
            }
        }
        else if (property == PropertyName.B)
        {
            B = value.AsInt32();
            if (TriggerOnPropertyChange)
            {
                In(new EventPushInfo());
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}