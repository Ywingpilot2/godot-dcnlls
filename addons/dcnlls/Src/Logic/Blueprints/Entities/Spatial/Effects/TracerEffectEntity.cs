using System.Diagnostics;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial.Effects;

[GlobalClass]
[Tool]
public partial class TracerEffectEntity : BaseEffectEntity
{
    [Export] public Mesh? Mesh { get; set; }
    [Export] public bool ShadowEnabled { get; set; }
    [Export] public float Velocity { get; set; } = 1;
    
    [InputProperty]
    public Vector3 EndPoint { get; set; }

    private bool _playing;

    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> outputs = base.GetOutputEvents();
        outputs.Add("Finished");
        
        return outputs;
    }

    private Rid _instance;

    public override void _Enter()
    {
        base._Enter();
        _instance = RenderingServer.InstanceCreate();
        RenderingServer.InstanceSetScenario(_instance, World.Scenario);
        Debug.Assert(Mesh != null, nameof(Mesh) + " != null");
        RenderingServer.InstanceSetBase(_instance, Mesh.GetRid());
        RenderingServer.InstanceSetTransform(_instance, GlobalTransform);
        if (ShadowEnabled)
            RenderingServer.InstanceGeometrySetCastShadowsSetting(_instance, RenderingServer.ShadowCastingSetting.On);
        else
            RenderingServer.InstanceGeometrySetCastShadowsSetting(_instance, RenderingServer.ShadowCastingSetting.Off);
        
        RenderingServer.InstanceSetVisible(_instance, true);
    }

    [EventInput]
    public void In()
    {
        _playing = true;
    }

    [EventInput]
    public void Stop()
    {
        _playing = false;
    }

    protected override void _Process(double delta)
    {
        base._Process(delta);
        if (_playing)
        {
            Vector3 globalEndPoint = EndPoint;
            if (GlobalPosition.IsEqualApprox(globalEndPoint) || GlobalPosition.DistanceTo(globalEndPoint) < Velocity * delta)
            {
                GlobalPosition = globalEndPoint;
                _playing = false;
                PushEvent("Finished", new EventPushInfo());
            }
            else
            {
                GlobalPosition = GlobalPosition.MoveToward(globalEndPoint, Mathf.Min((float)(Velocity * delta), GlobalPosition.DistanceTo(globalEndPoint)));
            }
        }
    }

    protected override void _TransformChanged()
    {
        base._TransformChanged();
        if (_instance.IsValid)
            RenderingServer.InstanceSetTransform(_instance, GlobalTransform);
    }

    protected override void _Destroy()
    {
        if (_instance.IsValid)
            RenderingServer.FreeRid(_instance);
        
        base._Destroy();
    }
}