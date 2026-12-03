using System.Collections.Immutable;
using System.Diagnostics;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial.Effects;

[GlobalClass]
[Tool]
public partial class FireTracerEffectEntity : BaseEffectEntity
{
    private record Tracer(Rid Rid, Transform3D Transform, Vector3 EndPoint)
    {
        public Transform3D Transform { get; set; } = Transform;
    }

    [Export] public Mesh? Mesh { get; set; }
    [Export] public bool ShadowEnabled { get; set; } = false;
    [Export] public float Velocity { get; set; } = 1;
    
    [InputProperty]
    public Vector3 EndPoint { get; set; }

    [OutputProperty]
    public Transform3D HitPoint
    {
        get;
        set
        {
            field = value;
            PushPropertyUpdate(PropertyName.HitPoint, value);
        }
    }
    
    private ImmutableList<Tracer> _tracers = [];

    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> outputEvents = base.GetOutputEvents();
        outputEvents.Add("TracerHit");
        
        return outputEvents;
    }

    protected override void _EffectsProcess(double delta)
    {
        ImmutableList<Tracer> tracers = _tracers;
        for (int i = 0; i < tracers.Count; i++)
        {
            Tracer tracer = tracers[i];
            Vector3 orig = tracer.Transform.Origin;
            if (orig.IsEqualApprox(tracer.EndPoint) || orig.DistanceTo(tracer.EndPoint) < Velocity * delta)
            {
                HitPoint = new Transform3D(Basis.Identity, tracer.EndPoint);
                PushEvent("TracerHit", new EventPushInfo());
                CallDeferred(MethodName.FreeServerRid, tracer.Rid);
                _tracers = _tracers.Remove(tracer);
            }
            else
            {
                tracer.Transform = tracer.Transform with
                {
                    Origin = tracer.Transform.Origin.MoveToward(tracer.EndPoint, (float)(Velocity * delta))
                };
                RenderingServer.InstanceSetTransform(tracer.Rid, tracer.Transform);
            }
        }
    }

    private void FreeServerRid(Rid rid)
    {
        RenderingServer.FreeRid(rid);
    }

    protected override void _Destroy()
    {
        foreach (Tracer tracer in _tracers)
        {
            RenderingServer.FreeRid(tracer.Rid);
        }
        
        _tracers = [];
        base._Destroy();
    }

    [EventInput]
    public void Fire()
    {
        Debug.Assert(Mesh != null, nameof(Mesh) + " != null");
        Rid instance = RenderingServer.InstanceCreate();
        RenderingServer.InstanceSetScenario(instance, World.Scenario);
        RenderingServer.InstanceSetBase(instance, Mesh.GetRid());
        RenderingServer.InstanceSetTransform(instance, GlobalTransform);
        if (ShadowEnabled)
            RenderingServer.InstanceGeometrySetCastShadowsSetting(instance, RenderingServer.ShadowCastingSetting.On);
        else
            RenderingServer.InstanceGeometrySetCastShadowsSetting(instance, RenderingServer.ShadowCastingSetting.Off);
        
        RenderingServer.InstanceSetVisible(instance, true);
        
        Tracer tracer = new Tracer(instance, GlobalTransform, EndPoint);
        _tracers = _tracers.Add(tracer);
    }
}