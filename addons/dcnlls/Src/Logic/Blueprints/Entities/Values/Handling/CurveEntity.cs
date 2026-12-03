using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class CurveEntity : BaseEntity
{
    [Export] public Curve? Curve { get; set; }
    [InputProperty] public float In;
    [OutputProperty] public float Out;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            In = value.AsSingle();
            if (Curve != null)
            {
                Out = Curve.SampleBaked(In);
                PushPropertyUpdate(PropertyName.Out, Out);
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}