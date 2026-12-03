using Godot;

namespace DCNLLS.Logic.Effects;

[GlobalClass]
[Tool]
public partial class ParticleEmitter : Resource
{
    [Signal]
    public delegate void StartedEventHandler();
    
    [Signal]
    public delegate void FinishedEventHandler();
    
    [Export] public int Amount = 8;
    [Export(PropertyHint.Range, "0.0,1.0")] public float AmountRatio = 1;

    [ExportGroup("Time")]
    [Export(PropertyHint.Range, "0,600,or_greater,prefix:s")] public float ParticleLifeTime = 1;
    [Export(PropertyHint.Range, "0.0,1.0")] public float InterpToEnd;
    [Export(PropertyHint.Range, "0,10,or_greater,prefix:s")] public float PreProcess;
    [Export(PropertyHint.Range, "0.1,2.0,or_greater")] public float SpeedScale = 1;
    [Export] public bool OneShot;
    [Export(PropertyHint.Range, "0.0,1.0")] public float ParticleRandomnessRatio;
    [Export(PropertyHint.Range, "0.0,1.0")] public float ParticleExplosivenessRatio;
    [Export(PropertyHint.Range, "0,1000,prefix:FPS")] public int FixedFramerate = 30;
    [Export] public bool FractionalDelta = true;
    [Export] public bool Interpolate = true;

    [ExportGroup("Drawing")] 
    [Export] public bool ShadowEnabled;
    [Export] public bool LocalCoords;
    [Export] public Vector3 AabbPosition = Vector3.Zero;
    [Export] public Vector3 AabbSize = Vector3.One;

    [ExportGroup("Process Material")] 
    [Export] public Material? ProcessMaterial;

    [ExportGroup("Draw Passes")]
    [Export] public RenderingServer.ParticlesDrawOrder DrawOrder;
    [Export] public Mesh[] DrawPasses = [];
    
    public SpawnedParticleEmitter Create(Rid scenario, Transform3D transform)
    {
        Rid rid = RenderingServer.ParticlesCreate();
        
        RenderingServer.ParticlesSetMode(rid, RenderingServer.ParticlesMode.Mode3D);

        RenderingServer.ParticlesSetAmount(rid, Amount);
        RenderingServer.ParticlesSetAmountRatio(rid, AmountRatio);
        RenderingServer.ParticlesSetRandomnessRatio(rid, ParticleRandomnessRatio);
        RenderingServer.ParticlesSetExplosivenessRatio(rid, ParticleExplosivenessRatio);
        
        RenderingServer.ParticlesSetLifetime(rid, ParticleLifeTime);
        RenderingServer.ParticlesSetInterpToEnd(rid, InterpToEnd);
        RenderingServer.ParticlesSetPreProcessTime(rid, PreProcess);
        RenderingServer.ParticlesSetSpeedScale(rid, SpeedScale);
        RenderingServer.ParticlesSetOneShot(rid, OneShot);
        RenderingServer.ParticlesSetFixedFps(rid, FixedFramerate);
        RenderingServer.ParticlesSetFractionalDelta(rid, FractionalDelta);
        RenderingServer.ParticlesSetInterpolate(rid, Interpolate);

        if (ProcessMaterial != null) 
            RenderingServer.ParticlesSetProcessMaterial(rid, ProcessMaterial.GetRid());
        else
            GD.PushWarning("ProcessMaterial is missing");

        RenderingServer.ParticlesSetCustomAabb(rid, new Aabb((Vector3.Zero - (AabbSize / 2)) + AabbPosition, AabbSize));
        RenderingServer.ParticlesSetUseLocalCoordinates(rid, LocalCoords);
        RenderingServer.ParticlesSetDrawOrder(rid, DrawOrder);

        RenderingServer.ParticlesSetDrawPasses(rid, DrawPasses.Length);
        for (int i = 0; i < DrawPasses.Length; i++)
        {
            Rid meshRid = DrawPasses[i].GetRid();
            
            RenderingServer.ParticlesSetDrawPassMesh(rid, i, meshRid);
        }

        Rid instance = RenderingServer.InstanceCreate();
        RenderingServer.InstanceSetScenario(instance, scenario);
        RenderingServer.InstanceSetBase(instance, rid);
        
        if (ShadowEnabled)
            RenderingServer.InstanceGeometrySetCastShadowsSetting(instance, RenderingServer.ShadowCastingSetting.On);
        else
            RenderingServer.InstanceGeometrySetCastShadowsSetting(instance, RenderingServer.ShadowCastingSetting.Off);
        
        SpawnedParticleEmitter emitter = new SpawnedParticleEmitter(rid, instance, transform);
        emitter.Amount = Amount;
        emitter.AmountRatio = AmountRatio;
        return emitter;
    }
}