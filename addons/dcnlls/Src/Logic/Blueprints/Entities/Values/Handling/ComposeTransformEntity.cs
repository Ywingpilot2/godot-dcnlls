using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class ComposeTransformEntity : BaseEntity
{
    [InputProperty] public Vector3 Origin;
    [InputProperty] public Basis Basis = Basis.Identity;
    [OutputProperty] public Transform3D Transform;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Origin)
        {
            Origin = value.AsVector3();
            Transform = new Transform3D(Basis, Origin);
            PushPropertyUpdate(PropertyName.Transform, Transform);
        }

        if (property == PropertyName.Basis)
        {
            Basis = value.AsBasis();
            Transform = new Transform3D(Basis, Origin);
            PushPropertyUpdate(PropertyName.Transform, Transform);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}