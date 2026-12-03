using System.Diagnostics;
using System.IO;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities.Spatial;
using DCNLLS.Networking;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Reference;

[GlobalClass]
[Tool]
public partial class BlueprintReferenceEntity : BaseSpatialEntity
{
    // TODO: fix the name of this variable
    [Export] public new Blueprint? Blueprint
    {
        get;
        set
        {
            field = value;
#if TOOLS
            _editorBlueprint = value;
            EmitChanged();
#endif
        }
    }

#if TOOLS
    private Blueprint? _editorBlueprint;
    
    public override string GetSubHeader()
    {
        if (Blueprint == null)
            return string.Empty;
        
        return $"Blueprint: {Path.GetFileNameWithoutExtension(Blueprint.ResourcePath)}";
    }
    
    public override Array<StringName> GetInputEvents()
    {
        Array<StringName> baseEvents = base.GetInputEvents();
        
        if (_editorBlueprint != null)
        {
            return [..baseEvents, .._editorBlueprint.InterfaceEntity.GetOutputEvents()];
        }
        
        return baseEvents;
    }

    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> baseEvents = base.GetOutputEvents();
        
        if (_editorBlueprint != null)
        {
            return [..baseEvents, .._editorBlueprint.InterfaceEntity.GetInputEvents()];
        }

        return baseEvents;
    }

    public override Array<StringName> GetPropertyInputs()
    {
        Array<StringName> baseProperties = base.GetPropertyInputs();
        if (_editorBlueprint != null)
        {
            return [..baseProperties, .._editorBlueprint.InterfaceEntity.GetPropertyOutputs()];
        }
        
        return baseProperties;
    }

    public override Array<StringName> GetPropertyOutputs()
    {
        Array<StringName> baseProperties = base.GetPropertyOutputs();
        
        if (_editorBlueprint != null)
        {
            return [..baseProperties, .._editorBlueprint.InterfaceEntity.GetPropertyInputs()];
        }
        
        return baseProperties;
    }

    public override string GetPropertyInputType(StringName property)
    {
        string type = base.GetPropertyInputType(property);
        if (_editorBlueprint != null && string.IsNullOrEmpty(type))
        {
            return _editorBlueprint.InterfaceEntity.GetPropertyOutputType(property);
        }
        
        return type;
    }

    public override string GetPropertyOutputType(StringName property)
    {
        string type = base.GetPropertyOutputType(property);
        
        if (_editorBlueprint != null && string.IsNullOrEmpty(type))
        {
            return _editorBlueprint.InterfaceEntity.GetPropertyInputType(property);
        }
        
        return type;
    }

    public override Realm GetPropInputRealm(StringName name)
    {
        if (name == BaseSpatialEntity.PropertyName.GlobalTransform)
            return Realm;
        
        if (_editorBlueprint != null)
        {
            return _editorBlueprint.InterfaceEntity.GetPropOutputRealm(name);
        }
        
        return base.GetPropInputRealm(name);
    }

    public override Realm GetPropOutputRealm(StringName name)
    {
        if (name == BaseSpatialEntity.PropertyName.GlobalTransform)
            return Realm;
        
        if (_editorBlueprint != null)
        {
            return _editorBlueprint.InterfaceEntity.GetPropInputRealm(name);
        }
        
        return base.GetPropOutputRealm(name);
    }

    public override Realm GetEventInputRealm(StringName name)
    {
        if (name == BaseSpatialEntity.PropertyName.GlobalTransform)
            return Realm;
        
        if (_editorBlueprint != null)
        {
            return _editorBlueprint.InterfaceEntity.GetEventOutputRealm(name);
        }
        
        return base.GetEventInputRealm(name);
    }

    public override Realm GetEventOutputRealm(StringName name)
    {
        if (name == BaseSpatialEntity.PropertyName.GlobalTransform)
            return Realm;
        
        if (_editorBlueprint != null)
        {
            return _editorBlueprint.InterfaceEntity.GetEventInputRealm(name);
        }
        
        return base.GetEventOutputRealm(name);
    }
#endif

    private string[]? _readyEventPushes = [];
    private Blueprint? _unqiueBlueprint;
    public override void _Enter()
    {
        Debug.Assert(Blueprint != null);
        
        _unqiueBlueprint = (Blueprint)Blueprint.DuplicateDeep();
        _unqiueBlueprint.OnOutputEventPushed += BlueprintOnOnOutputEventPushed;
        _unqiueBlueprint.OnOutputPropertyPushed += BlueprintOnOnOutputPropertyPushed;
        _unqiueBlueprint.Setup(AttachedNode);
        if (_unqiueBlueprint is SpatialBlueprint spatialBlueprint)
        {
            spatialBlueprint.TopLevel = true;
            spatialBlueprint.GlobalTransform = GlobalTransform;
        }
    }

    public override void _Ready()
    {
        if (_readyEventPushes != null)
        {
            foreach (string push in _readyEventPushes)
            {
                PushEvent(push, new EventPushInfo());
            }
        }

        _readyEventPushes = null;
    }

    protected override void _Process(double delta)
    {
        base._Process(delta);
        _unqiueBlueprint?.Process(delta);
    }

    protected override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        _unqiueBlueprint?.PhysicsProcess(delta);
    }

    public override void _Input(InputEvent inputEvent)
    {
        base._Input(inputEvent);
        _unqiueBlueprint?.Input(inputEvent);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        base._UnhandledInput(inputEvent);
        _unqiueBlueprint?.UnhandledInput(inputEvent);
    }

    protected override void _LogicProcess(double delta)
    {
        base._LogicProcess(delta);
        _unqiueBlueprint?.LogicLoop(delta);
    }

    protected override void _Destroy()
    {
        if (_unqiueBlueprint != null)
        {
            _unqiueBlueprint.OnOutputEventPushed -= BlueprintOnOnOutputEventPushed;
            _unqiueBlueprint.OnOutputPropertyPushed -= BlueprintOnOnOutputPropertyPushed;
            _unqiueBlueprint.Destroy();
            _unqiueBlueprint = null;
        }
        
        base._Destroy();
    }

    protected override void _TransformChanged()
    {
        if (!HasEntered)
            return;

        if (_unqiueBlueprint is SpatialBlueprint spatialBlueprint)
        {
            spatialBlueprint.GlobalTransform = GlobalTransform;
        }
    }

    private void BlueprintOnOnOutputPropertyPushed(string propertyName, Variant value)
    {
        if (!HasEntered)
            CallDeferred(BaseEntity.MethodName.PushPropertyUpdate, propertyName, value);
        else
            PushPropertyUpdate(propertyName, value);
    }

    private void BlueprintOnOnOutputEventPushed(string eventName)
    {
        if (!HasEntered)
        {
            Debug.Assert(_readyEventPushes != null, nameof(_readyEventPushes) + " != null");
            _readyEventPushes = [.. _readyEventPushes, eventName];
        }
        else
        {
            PushEvent(eventName, new EventPushInfo());
        }
    }

    public override Variant GetPropertyOutput(StringName property)
    {
        return _unqiueBlueprint.InterfaceEntity.GetPropertyOutput(property);
    }

    public override void _OnEventPushed(string eventName, EventPushInfo pushInfo)
    {
        _unqiueBlueprint?.PushInputEvent(eventName);
        base._OnEventPushed(eventName, pushInfo);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        _unqiueBlueprint?.PushInputProperty(property, value);
        base._OnPropertyUpdate(property, value);
    }
}