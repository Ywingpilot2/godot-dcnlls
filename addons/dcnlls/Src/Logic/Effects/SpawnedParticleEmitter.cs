using System;
using System.Diagnostics.CodeAnalysis;
using DCNLLS.Levels;
using Godot;

namespace DCNLLS.Logic.Effects;

public class SpawnedParticleEmitter : ILoopActor, IEquatable<SpawnedParticleEmitter>
{
    public SpawnedParticleEmitter(Rid emitterRid, Rid instanceRid, Transform3D transform)
    {
        EmitterRid = emitterRid;
        InstanceRid = instanceRid;
        SetTransform(transform);
    }

    public delegate void StartedEventHandler();
    public delegate void FinishedEventHandler();
    
    public event StartedEventHandler Started;
    public event FinishedEventHandler Finished;
    
    public bool Emitting
    {
        get;
        private set
        {
            bool orig = field;
            field = value;
            
            if (value)
            {
                Started?.Invoke();
            }
            else if (orig)
            {
                Finished?.Invoke();
            }
        }
    }
    
    [Export]
    public int Amount
    {
        get;
        set
        {
            RenderingServer.ParticlesSetAmount(EmitterRid, value);
            field = value;
        }
    } = 8;
    
    [Export(PropertyHint.Range, "0.0,1.0")]
    public float AmountRatio
    {
        get;
        set
        {
            RenderingServer.ParticlesSetAmountRatio(EmitterRid, value);
            field = value;
        }
    } = 1;

    public Rid EmitterRid { get; set; }
    public Rid InstanceRid { get; set; }

    public void SetTransform(Transform3D transform3D)
    {
        RenderingServer.InstanceSetTransform(InstanceRid, transform3D);
    }

    public void EffectsLoop(double delta)
    {
        RenderingServer.ParticlesRequestProcess(EmitterRid);
        Emitting = RenderingServer.ParticlesGetEmitting(EmitterRid);
    }

    public void StartEmitting()
    {
        RenderingServer.ParticlesSetEmitting(EmitterRid, true);
        Emitting = true;
    }
    
    public void StopEmitting()
    {
        RenderingServer.ParticlesSetEmitting(EmitterRid, false);
        Emitting = false;
    }
    
    public void Restart()
    {
        RenderingServer.ParticlesRestart(EmitterRid);
        if (!RenderingServer.ParticlesGetEmitting(EmitterRid))
            RenderingServer.ParticlesSetEmitting(EmitterRid, true);
    }
    
    public void Destroy()
    {
        if (EmitterRid.IsValid)
            RenderingServer.FreeRid(EmitterRid);
        
        if (InstanceRid.IsValid)
            RenderingServer.FreeRid(InstanceRid);

        EmitterRid = default;
        InstanceRid = default;
    }

    ~SpawnedParticleEmitter()
    {
        Destroy();
    }
    
    public bool Equals(SpawnedParticleEmitter other)
    {
        return EmitterRid == other.EmitterRid && InstanceRid == other.InstanceRid;
    }

    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        if (obj is not SpawnedParticleEmitter other)
            return false;
        
        return Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(EmitterRid, InstanceRid);
    }
}