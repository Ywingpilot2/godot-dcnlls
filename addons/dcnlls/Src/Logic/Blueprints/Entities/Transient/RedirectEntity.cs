#if TOOLS
using DCNLLS.Editor;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Transient;

[GlobalClass]
[Tool]
public partial class RedirectEntity : BaseEntity
{
    /// <summary>
    /// The direction this entity is facing
    /// </summary>
    [Export] public PortDirection RedirectDirection { get; set; }
    
    /// <summary>
    /// The kind of port we are redirecting
    /// </summary>
    [Export] public SharedRedirectData SharedData { get; set; }
    public ConnectionKind ConnectionKind => SharedData.ConnectionKind;
    [Export] public uint Sibling { get; set; }

    private void SharedDataOnChanged()
    {
        EmitChanged();
    }

    public override Array<StringName> GetPropertyInputs()
    {
        if (ConnectionKind != ConnectionKind.Property)
            return new Array<StringName>();

        if (RedirectDirection == PortDirection.In)
            return ["In"];

        return new Array<StringName>();
    }

    public override Array<StringName> GetPropertyOutputs()
    {
        if (ConnectionKind != ConnectionKind.Property)
            return new Array<StringName>();
        
        if (RedirectDirection == PortDirection.Out)
            return ["Out"];

        return new Array<StringName>();
    }

    public override Array<StringName> GetInputEvents()
    {
        if (ConnectionKind != ConnectionKind.Event)
            return new Array<StringName>();
        
        if (RedirectDirection == PortDirection.In)
            return ["In"];

        return new Array<StringName>();
    }

    public override Array<StringName> GetOutputEvents()
    {
        if (ConnectionKind != ConnectionKind.Event)
            return new Array<StringName>();
        
        if (RedirectDirection == PortDirection.Out)
            return ["Out"];

        return new Array<StringName>();
    }

    public override void _OnEventPushed(string eventName, EventPushInfo pushInfo)
    {
        if (RedirectDirection == PortDirection.In)
        {
            ((RedirectEntity)Blueprint.GetRuntimeEntity(Sibling)).ForcePushEvent(pushInfo);
        }
        else
        {
            base._OnEventPushed(eventName, pushInfo);
        }
    }

    public override string GetPropertyInputType(StringName property)
    {
        return "";
    }

    public override string GetPropertyOutputType(StringName property)
    {
        return "";
    }

    public void ForcePushEvent(EventPushInfo pushInfo)
    {
        PushEvent("Out", pushInfo);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (RedirectDirection == PortDirection.In)
        {
            ((RedirectEntity)Blueprint.GetRuntimeEntity(Sibling)).ForcePushProperty(value);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private Variant _propertyOut;
    public void ForcePushProperty(Variant value)
    {
        _propertyOut = value;
        PushPropertyUpdate("Out");
    }

    public override Variant GetPropertyOutput(StringName property)
    {
        if (property == "Out")
            return _propertyOut;
        
        return base.GetPropertyOutput(property);
    }
}
#endif