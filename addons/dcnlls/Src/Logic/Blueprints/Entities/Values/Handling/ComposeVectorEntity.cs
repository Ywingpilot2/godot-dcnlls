using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class ComposeVectorEntity : BaseEntity
{
    [InputProperty] public float X;
    [InputProperty] public float Y;
    [InputProperty] public float Z;
    [OutputProperty] public Vector3 Out;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.X)
        {
            X = value.AsSingle();
            Compose();
        }
        else if (property == PropertyName.Y)
        {
            Y = value.AsSingle();
            Compose();
        }
        else if (property == PropertyName.Z)
        {
            Z = value.AsSingle();
            Compose();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private void Compose()
    {
        Out = new Vector3(X, Y, Z);
        PushPropertyUpdate(PropertyName.Out, Out);
    }
}