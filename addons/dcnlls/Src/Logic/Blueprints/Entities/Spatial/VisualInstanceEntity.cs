using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial;

[GlobalClass]
[Tool]
public abstract partial class VisualInstanceEntity : BaseSpatialEntity
{
    [Export]
    [InputProperty]
    public bool Visible
    {
        get;
        set
        {
            field = value;
            if (InstanceRid.IsValid)
                RenderingServer.InstanceSetVisible(InstanceRid, Visible);
        }
    } = true;

    [Export(PropertyHint.Layers3DRender)] public uint Layers { get; set; } = uint.MaxValue; 
    
    protected Rid InstanceRid { get; private set; }

    public override void _Enter()
    {
        base._Enter();
        InstanceRid = RenderingServer.InstanceCreate();
        RenderingServer.InstanceSetLayerMask(InstanceRid, Layers);
        RenderingServer.InstanceSetScenario(InstanceRid, World.Scenario);
        RenderingServer.InstanceSetTransform(InstanceRid, GlobalTransform);
        RenderingServer.InstanceSetVisible(InstanceRid, Visible);
    }

    protected void InstanceSetBase(Rid baseRid)
    {
        RenderingServer.InstanceSetBase(InstanceRid, baseRid);
    }
    
    protected override void _TransformChanged()
    {
        if (InstanceRid.IsValid)
            RenderingServer.InstanceSetTransform(InstanceRid, GlobalTransform);
    }

    protected override void _Destroy()
    {
        RenderingServer.FreeRid(InstanceRid);
        base._Destroy();
    }

    public override Rid _GetRid()
    {
        return InstanceRid;
    }
}