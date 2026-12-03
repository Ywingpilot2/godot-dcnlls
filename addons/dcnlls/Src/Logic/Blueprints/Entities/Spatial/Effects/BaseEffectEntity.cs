using DCNLLS.Levels;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial.Effects;

[GlobalClass]
[Tool]
public partial class BaseEffectEntity : BaseSpatialEntity, ILoopActor
{
    protected override void _Process(double delta)
    {
        base._Process(delta);
#if TOOLS
        if (Engine.IsEditorHint())
            EffectsProcess(delta);
#endif
    }

    public void EffectsProcess(double delta)
    {
        _EffectsProcess(delta);
    }

    protected virtual void _EffectsProcess(double delta)
    {
        
    }
}