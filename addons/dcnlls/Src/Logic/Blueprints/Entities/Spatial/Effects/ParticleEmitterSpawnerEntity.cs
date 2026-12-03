using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Effects;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial.Effects;

[GlobalClass]
[Tool]
public partial class ParticleEmitterSpawnerEntity : BaseEffectEntity
{
    [Export] public ParticleEmitter? EmitterSource { get; set; }

    [EventInput]
    public void Spawn()
    {
        if (Engine.IsEditorHint()) 
            return; // TODO: in engine support
        
        if (EmitterSource == null)
            return;

        SpawnedParticleEmitter particleEmitter = EmitterSource.Create(World.Scenario, GlobalTransform);
        particleEmitter.StartEmitting();
        GameRoot.RegisterParticleEmitter(particleEmitter);
    }
}