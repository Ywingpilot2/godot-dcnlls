using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class SetTransformScaleEntity : BaseEntity
{
    [Export] public Vector3 Scale { get; set; } = Vector3.One;
    
    [InputProperty]
    public Transform3D In
    {
        get;
        set
        {
            field = value;
            Out = field;
        }
    }

    [OutputProperty] public Transform3D Out
    {
        get;
        set
        {
            field = value with { Basis = new Basis(value.Basis.GetRotationQuaternion()) * Basis.FromScale(Scale) };
            PushPropertyUpdate(PropertyName.Out, field);
        }
    }
}