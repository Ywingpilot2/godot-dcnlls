using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class TransformLookingAtEntity : BaseEntity
{
    [InputProperty] public Transform3D Transform;
    [InputProperty] public Vector3 LookingAt;
    [OutputProperty] public Transform3D Out;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Transform)
        {
            if (Transform.Origin.IsEqualApprox(LookingAt))
                return;
            
            Transform = value.AsTransform3D();
            Out = Transform.LookingAt(LookingAt);
            PushPropertyUpdate(PropertyName.Out, Out);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}