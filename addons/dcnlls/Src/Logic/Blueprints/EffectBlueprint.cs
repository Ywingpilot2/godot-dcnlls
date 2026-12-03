using System;
using DCNLLS.Editor;
using DCNLLS.Levels;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Logic.Blueprints.Entities.Spatial.Effects;
using DCNLLS.Logic.Blueprints.Interface;
using Godot;

namespace DCNLLS.Logic.Blueprints;

[GlobalClass]
[Tool]
public partial class EffectBlueprint : SpatialBlueprint, ILoopActor
{
    public EffectBlueprint()
    {
        InterfaceEntity.InterfaceItems = 
            [
                new InterfaceItem("Play", ConnectionKind.Event, PortDirection.In),
                new InterfaceItem("Stop", ConnectionKind.Event, PortDirection.In),
                new InterfaceItem("Finished", ConnectionKind.Event, PortDirection.Out)
            ];
    }

    protected override void _Setup()
    {
        base._Setup();
        if (!Engine.IsEditorHint())
            GameRoot.RegisterEffectLoop(this);
    }

    public void EffectsLoop(double delta)
    {
        foreach (BaseEntity entity in Objects)
        {
            if (entity is not BaseEffectEntity effectEntity || !IsInstanceValid(entity))
                continue;

            try
            {
                effectEntity.EffectsProcess(delta);
            }
            catch (Exception e)
            {
                GD.PrintErr(e.ToString());
            }
        }
    }

    public override void Destroy()
    {
        GameRoot.UnregisterEffectLoop(this);
        base.Destroy();
    }

    public void Play()
    {
        PushInputEvent("Play");
    }

    public void Stop()
    {
        PushInputEvent("Stop");
    }
}