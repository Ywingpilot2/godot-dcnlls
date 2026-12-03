using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class DecomposeVectorEntity : BaseEntity
{
    [InputProperty] public Vector3 Vector;
    [OutputProperty] public float X;
    [OutputProperty] public float Y;
    [OutputProperty] public float Z;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Vector)
        {
            Vector = value.AsVector3();
            PushIfChanged(PropertyName.X, Vector.X);
            PushIfChanged(PropertyName.Y, Vector.Y);
            PushIfChanged(PropertyName.Z, Vector.Z);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}