using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class DecomposeTransformEntity : BaseEntity
{
    [InputProperty] public Transform3D Transform;
    [OutputProperty] public Vector3 Origin;
    [OutputProperty] public Basis Basis;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Transform)
        {
            Transform = value.AsTransform3D();
            Origin = Transform.Origin;
            Basis = Transform.Basis;
            PushPropertyUpdate(PropertyName.Origin, Origin);
            PushPropertyUpdate(PropertyName.Basis, Basis);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}