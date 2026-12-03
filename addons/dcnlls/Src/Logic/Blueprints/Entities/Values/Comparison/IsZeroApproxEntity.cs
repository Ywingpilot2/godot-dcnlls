using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Comparison;

[GlobalClass]
[Tool]
public partial class IsZeroApproxEntity : BaseEntity
{
    [InputProperty] public float Value;
    [OutputProperty] public bool Out;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Value)
        {
            Value = value.AsSingle();
            Out = Mathf.IsZeroApprox(Value);
            PushPropertyUpdate(PropertyName.Out, Out);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}