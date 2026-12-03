using DCNLLS.Collections;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Logic.Blueprints.Entities.Spatial;
using Godot;

namespace DCNLLS.Logic.Blueprints;

[GlobalClass]
[Tool]
public partial class BlueprintComponent : Node
{
    [Export] public Blueprint? SourceBlueprint { get; set; }
    [Export] public string[] PassThroughProperties { get; set; } = [];

#if TOOLS
    [ExportGroup("Editor")]
    [ExportToolButton("Reload Blueprint")]
    public Callable ReloadBlueprintCall => Callable.From(() =>
    {
        if (!SimulateInEditor)
            return;
        
        if (_blueprint != null)
            Destroy();
        
        if (SourceBlueprint == null)
            return;
        
        _blueprint = ResourceLoader.Load<Blueprint>(SourceBlueprint.ResourcePath, cacheMode:ResourceLoader.CacheMode.Ignore).Duplicate() as Blueprint;
        SetupBlueprint(GetParent());
    });
    
    [Export] public bool SimulateInEditor
    {
        get;
        set
        {
            field = value;
            if (field)
            {
                if (SourceBlueprint == null || GetParent() == null)
                    return;

                ReloadBlueprintCall.Call();
            }
            else if (_blueprint != null)
            {
                Destroy();
                _blueprint = null;
            }
        }
    }
    
    [ExportSubgroup("Event Inputs")]
    [ExportToolButton("Push Event")] public Callable PushInputEventCall => Callable.From(() => PushInputEvent(InputEventName));
    [Export] public StringName InputEventName { get; set; } = "";
#endif

    private Blueprint? _blueprint;

    public Blueprint? Blueprint => _blueprint;

    public NativeDictionary<StringName, Variant> InputProperties { get; set; } = new NativeDictionary<StringName, Variant>();

#if TOOLS
    public override void _EnterTree()
    {
        if (Engine.IsEditorHint())
        {
            if (SimulateInEditor)
            {
                ReloadBlueprintCall.Call();
            }
        }
    }
#endif

    protected virtual void SetupBlueprint(Node parent)
    {
        if (_blueprint == null || _blueprint.AttachedNode != GetParent())
        {
            if (SourceBlueprint != null) 
                _blueprint = (Blueprint)SourceBlueprint.DuplicateDeep();
        }
        
        Blueprint.Setup(parent);
#if TOOLS
        if (!Engine.IsEditorHint())
#endif
        {
            foreach (StringName property in PassThroughProperties)
            {
                Blueprint.PushInputProperty(property, parent.Get(property));
            }
        }

        foreach (StringName name in InputProperties.Keys)
        {
            Blueprint.PushInputProperty(name, InputProperties[name]);
        }
    }

    public override void _Ready()
    {
#if TOOLS
        if (Engine.IsEditorHint())
            return;
#endif
        
        SetupBlueprint(GetParent());
    }

    public override void _Process(double delta)
    {
#if TOOLS
        if (Engine.IsEditorHint() && !SimulateInEditor)
            return;
#endif

#if TOOLS
        if (!Engine.IsEditorHint())
#endif
        {
            PushThroughPasses();
        }
        
        if (_blueprint != null)
            _blueprint.Process(delta);
    }

    public override void _PhysicsProcess(double delta)
    {
#if TOOLS
        if (Engine.IsEditorHint() && !SimulateInEditor)
            return;
#endif
        
        if (_blueprint != null)
            _blueprint.PhysicsProcess(GetPhysicsProcessDeltaTime());
    }

    public override void _Input(InputEvent inputEvent)
    {
#if TOOLS
        if (Engine.IsEditorHint())
            return;
#endif
        
        _blueprint?.Input(inputEvent);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
#if TOOLS
        if (Engine.IsEditorHint())
            return;
#endif
        
        _blueprint?.UnhandledInput(inputEvent);
    }

    public override void _Notification(int what)
    {
#if TOOLS
        if (Engine.IsEditorHint() && !SimulateInEditor)
            return;
#endif
        
        if (what == NotificationPredelete || what == NotificationExitTree)
        {
            Destroy();
        }
        else
        {
            _blueprint?._Notification(what);
            _blueprint?.PropagateNotification(what);
        }
    }

    protected virtual void Destroy()
    {
        _blueprint?.Destroy();
    }

    public void PushInputEvent(StringName eventName)
    {
        PushThroughPasses();
        _blueprint?.PushInputEvent(eventName);
        if (_blueprint == null)
            GD.PushWarning("Pushed an input event before the blueprint was setup");
    }

    protected void PushThroughPasses()
    {
        Node parent = GetParent();
        foreach (string property in PassThroughProperties)
        {
            Blueprint.PushInputPropertyIfChanged(property, parent.Get(property));
        }
    }
}