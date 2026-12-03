using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial;

[GlobalClass]
[Tool]
public partial class MeshInstanceEntity : VisualInstanceEntity
{
    [Export] public Mesh? Mesh { get; set; }

    public override void _Enter()
    {
        base._Enter();
        if (Mesh != null)
            InstanceSetBase(Mesh.GetRid());
    }

    [EventInput]
    public void Show()
    {
        Visible = true;
    }

    [EventInput]
    public void Hide()
    {
        Visible = false;
    }
}