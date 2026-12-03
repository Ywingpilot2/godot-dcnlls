using System.Diagnostics;
using DCNLLS.Collections;
using Godot;

namespace DCNLLS.Logic.Blueprints;

[GlobalClass]
[Tool]
public partial class EffectBlueprintComponent : BlueprintComponent
{
    [Signal]
    public delegate void OnEffectFinishedEventHandler();
    
    [Export] public bool TopLevel { get; set; }
    [Export] public bool AutoStart { get; set; }
    public bool FreeOnFinished { get; set; }
    public Transform3D OverrideTransform { get; set; } = Transform3D.Identity;
#if TOOLS
    public bool EditorForceRun { get; set; }
#endif

    protected override void SetupBlueprint(Node parent)
    {
        base.SetupBlueprint(parent);
        
#if TOOLS
        if (!Engine.IsEditorHint() || EditorForceRun)
#endif
        {
            EffectBlueprint? effectBlueprint = Blueprint as EffectBlueprint;
            Debug.Assert(effectBlueprint != null, "effectBlueprint != null", "EffectBlueprintComponent only supports valid EffectBlueprints");

            effectBlueprint.TopLevel = TopLevel;
            effectBlueprint.Transform = OverrideTransform;
            effectBlueprint.OnOutputEventPushed += EffectBlueprintOnOnOutputEventPushed;

            if (AutoStart)
            {
                effectBlueprint.Play();
            }
        }
    }

    private void EffectBlueprintOnOnOutputEventPushed(string eventName)
    {
        if (eventName == "Finished")
        {
            EmitSignalOnEffectFinished();
            if (FreeOnFinished)
                QueueFree();
        }
    }

    public void Play()
    {
        PushThroughPasses();
        ((EffectBlueprint)Blueprint).Play();
    }

    public void Stop()
    {
        PushThroughPasses();
        ((EffectBlueprint)Blueprint).Stop();
    }

    protected override void Destroy()
    {
#if TOOLS
        if (!Engine.IsEditorHint() || EditorForceRun)
#endif
        {
            EffectBlueprint? effectBlueprint = Blueprint as EffectBlueprint;
            effectBlueprint?.OnOutputEventPushed -= EffectBlueprintOnOnOutputEventPushed;
        }
        
        base.Destroy();
    }

    public static EffectBlueprintComponent CreateEffectBlueprint(EffectBlueprint effectBlueprint, Transform3D transform, NativeDictionary<StringName, Variant>? inputs = null)
    {
        EffectBlueprintComponent blueprintComponent = new EffectBlueprintComponent();
        blueprintComponent.SourceBlueprint = effectBlueprint;
        blueprintComponent.FreeOnFinished = true;
        blueprintComponent.AutoStart = true;
        blueprintComponent.TopLevel = true;
        blueprintComponent.OverrideTransform = transform;
        if (inputs != null)
            blueprintComponent.InputProperties = inputs;

#if TOOLS
        if (Engine.IsEditorHint())
        {
            blueprintComponent.SimulateInEditor = true;
            blueprintComponent.EditorForceRun = true;
            return blueprintComponent;
        }
#endif
        
        return blueprintComponent;
    }
}