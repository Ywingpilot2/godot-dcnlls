using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Effects;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial.Effects;

[GlobalClass]
[Tool]
public partial class ParticleEmitterReferenceEntity : BaseEffectEntity
{
    [Export] public bool AutoStart { get; set; }
    [Export] public bool RestartOnPlay { get; set; }
    
    // TODO: Different particle emitters depending on effects quality profile option
    [Export] public ParticleEmitter? ParticleEmitter { get; set; }
    private SpawnedParticleEmitter? _uniqueEmitter;

    [InputProperty]
    public float AmountRatioOverride
    {
        get;
        set
        {
            if (_uniqueEmitter == null)
                return;
            
            _uniqueEmitter.AmountRatio = Mathf.Clamp(value, 0, 1);
            field = value;
        }
    }

    [OutputProperty]
    public bool Emitting
    {
        get;
        private set
        {
            bool orig = field;
            field = value;
            if (value != orig)
            {
                PushPropertyUpdate(PropertyName.Emitting, value);
                if (value)
                {
                    PushEvent("Started", new EventPushInfo());
                }
                else if (orig)
                {
                    PushEvent("Finished", new EventPushInfo());
                }
            }
        }
    }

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
        if (ParticleEmitter == null)
            return;
        
        _uniqueEmitter = ParticleEmitter.Create(World.Scenario, GlobalTransform);
        _uniqueEmitter.Started += ParticleEmitterOnEmitterStarted;
        _uniqueEmitter.Finished += ParticleEmitterOnEmitterFinished;
    }

    private void ParticleEmitterOnEmitterStarted()
    {
        Emitting = true;
    }

    private void ParticleEmitterOnEmitterFinished()
    {
        Emitting = false;
    }

    public override void _Ready()
    {
        base._Ready();
        if (AutoStart)
        {
            StartEmitting();
        }
    }

    protected override void _Process(double delta)
    {
        base._Process(delta);
        if (_uniqueEmitter == null)
            return;
        
        _uniqueEmitter.EffectsLoop(delta);
    }

    protected override void _TransformChanged()
    {
        base._TransformChanged();
        if (_uniqueEmitter == null)
            return;

        _uniqueEmitter.SetTransform(GlobalTransform);
    }

    protected override void _Destroy()
    {
        base._Destroy();
        if (_uniqueEmitter == null)
            return;
        
        _uniqueEmitter.Finished -= ParticleEmitterOnEmitterFinished;
        _uniqueEmitter.Started -= ParticleEmitterOnEmitterStarted;
        _uniqueEmitter.Destroy();
    }

    [EventInput]
    public void StartEmitting()
    {
        if (_uniqueEmitter == null)
        {
            PushEvent("Finished");
            GD.Print("Missing particle emitter");
            return;
        }

        if (_uniqueEmitter.Emitting && RestartOnPlay)
        {
            _uniqueEmitter.Restart();
        }
        else
        {
            _uniqueEmitter.StartEmitting();
        }
    }

    [EventInput]
    public void StopEmitting()
    {
        _uniqueEmitter?.StopEmitting();
    }
    
    [EventInput]
    public void Restart()
    {
        _uniqueEmitter?.Restart();
    }
}