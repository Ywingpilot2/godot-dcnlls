using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities.Spatial;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class ToGlobalTransformEntity : BaseSpatialEntity
{
    [InputProperty]
    public Transform3D InTrans
    {
        get;
        set
        {
            field = value;
            Out = GlobalTransform * value;
        }
    }

    [InputProperty]
    public Vector3 InPos
    {
        get;
        set
        {
            field = value;
            InTrans = new Transform3D(Basis.Identity, field);
        }
    }

    [OutputProperty]
    public Transform3D Out
    {
        get;
        set
        {
            field = value;
            PushPropertyUpdate(PropertyName.Out, value);

            OutPos = field.Origin;
        }
    }
    
    [OutputProperty]
    public Vector3 OutPos
    {
        get;
        set
        {
            field = value;
            PushPropertyUpdate(PropertyName.OutPos, value);
        }
    }
}