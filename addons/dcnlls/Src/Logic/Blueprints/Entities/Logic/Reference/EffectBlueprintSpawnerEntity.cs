using System;
using System.Diagnostics;
using DCNLLS.Collections;
using DCNLLS.Levels;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities.Spatial;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Reference;

[GlobalClass]
[Tool]
public partial class EffectBlueprintSpawnerEntity : BaseSpatialEntity
{
    [Export]
    public EffectBlueprint? SourceBlueprint
    {
        get;
        set
        {
            field = value;
            EmitChanged();
        }
    }
    
    [Obsolete]
    public string BlueprintPath
    {
        get;
        set => SourceBlueprint = ResourceLoader.Load<EffectBlueprint>(value);
    } = "Res://";
    private readonly NativeDictionary<StringName, Variant> _inputs = new NativeDictionary<StringName, Variant>();

#if TOOLS
    public override Array<StringName> GetPropertyInputs()
    {
        Array<StringName> inputs = base.GetPropertyInputs();

        if (SourceBlueprint != null)
        {
            EffectBlueprint blueprint = ResourceLoader.Load<EffectBlueprint>(SourceBlueprint.ResourcePath);
            foreach (StringName output in blueprint.InterfaceEntity.GetPropertyOutputs())
            {
                inputs.Add(output);
            }
        }
        
        return inputs;
    }
#endif

    [EventInput]
    public void Spawn()
    {
        if (SourceBlueprint == null)
            return;
        
        EffectBlueprintComponent blueprintComponent = EffectBlueprintComponent.CreateEffectBlueprint((EffectBlueprint)SourceBlueprint.DuplicateDeep(), GlobalTransform, _inputs);
#if TOOLS
        if (Engine.IsEditorHint())
        {
            AttachedNode.CallThreadSafe(Node.MethodName.AddChild, blueprintComponent);
            return;
        }
#endif
        
        Debug.Assert(LevelRoot.Instance != null);
        LevelRoot.Instance.CallThreadSafe(Node.MethodName.AddChild, blueprintComponent);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        _inputs[property] = value;
        base._OnPropertyUpdate(property, value);
    }
}