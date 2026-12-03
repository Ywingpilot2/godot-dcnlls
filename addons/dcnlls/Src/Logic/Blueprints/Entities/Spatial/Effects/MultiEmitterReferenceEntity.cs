using System.Linq;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Effects;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial.Effects;

[GlobalClass]
[Tool]
public partial class MultiEmitterReferenceEntity : BaseEffectEntity
{
    [Export] public bool AutoStart { get; set; }

    [Export] public ParticleEmitter[] ParticleEmitters { get; set; } = [];
    private SpawnedParticleEmitter[] _uniqueEmitters = [];

    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> outputEvents = base.GetOutputEvents();
        outputEvents.Add("Started");
        outputEvents.Add("Finished");

        return outputEvents;
    }

    public override void _Enter()
    {
        base._Enter();

        _uniqueEmitters = new SpawnedParticleEmitter[ParticleEmitters.Length];
        for (int i = 0; i < ParticleEmitters.Length; i++)
        {
            ParticleEmitter emitter = ParticleEmitters[i];
            _uniqueEmitters[i] = emitter.Create(World.Scenario, GlobalTransform);
            _uniqueEmitters[i].Finished += ParticleEmitterOnEmitterFinished;
        }
    }

    public override void _Ready()
    {
        base._Ready();
        if (AutoStart)
            StartEmitting();
    }

    protected override void _Process(double delta)
    {
        base._Process(delta);
        foreach (SpawnedParticleEmitter emitter in _uniqueEmitters)
        {
            emitter.EffectsLoop(delta);
        }
    }
    
    protected override void _TransformChanged()
    {
        base._TransformChanged();
        foreach (SpawnedParticleEmitter emitter in _uniqueEmitters)
        {
            emitter.SetTransform(GlobalTransform);
        }
    }

    private void ParticleEmitterOnEmitterFinished()
    {
        if (_uniqueEmitters.All(emitter => !emitter.Emitting))
            PushEvent("Finished", new EventPushInfo());
    }

    protected override void _Destroy()
    {
        foreach (SpawnedParticleEmitter emitter in _uniqueEmitters)
        {
            emitter.Finished -= ParticleEmitterOnEmitterFinished;
            emitter.StopEmitting();
            emitter.Destroy();
        }

        _uniqueEmitters = [];
        base._Destroy();
    }

    [EventInput]
    public void StartEmitting()
    {
        foreach (SpawnedParticleEmitter emitter in _uniqueEmitters)
        {
            emitter.StartEmitting();
        }
        
        PushEvent("Started");
    }
}