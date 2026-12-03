using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class SchematicChannelData : Resource
{
    [Signal]
    public delegate void PropertyChangedEventHandler(StringName propertyName, Variant value);
    
    [Signal]
    public delegate void EventChangedEventHandler(StringName eventName);

    [Export]
    public Array<StringName> PropertyNames { get; set; } = new Array<StringName>();
    
    public Dictionary<StringName, Variant> PropertyValues { get; set; } = new Dictionary<StringName, Variant>();

    [Export]
    public Array<StringName> EventNames { get; set; } = new Array<StringName>();

    public SchematicChannelData()
    {
        foreach (StringName propertyName in PropertyNames)
        {
            PropertyValues[propertyName] = new Variant();
        }
    }

    public void PushProperty(StringName propertyName, Variant value)
    {
        PropertyValues[propertyName] = value;
        EmitSignalPropertyChanged(propertyName, value);
    }

    public void PushEvent(StringName eventName)
    {
        EmitSignalEventChanged(eventName);
    }
}