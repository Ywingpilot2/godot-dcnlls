using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class SchematicChannelEntity : BaseEntity
{
    private SchematicChannelData? _schematicChannelData;

    [Export]
    public SchematicChannelData? SchematicChannelData
    {
        get => _schematicChannelData;
        set
        {
            if (_schematicChannelData != null)
            {
                _schematicChannelData.Changed -= SchematicChannelDataOnChanged;
                _schematicChannelData.PropertyChanged -= SchematicChannelDataOnPropertyChanged;
                _schematicChannelData.EventChanged -= SchematicChannelDataOnEventChanged;
            }
            
            _schematicChannelData = value;
            
            if (_schematicChannelData != null)
            {
                _schematicChannelData.Changed += SchematicChannelDataOnChanged;
                _schematicChannelData.PropertyChanged += SchematicChannelDataOnPropertyChanged;
                _schematicChannelData.EventChanged += SchematicChannelDataOnEventChanged;
            }
        }
    }

    private Array<StringName> _propertyInputs = new Array<StringName>();
    private Array<StringName> _propertyOutputs = new Array<StringName>();
    private Array<StringName> _eventInputs = new Array<StringName>();
    private Array<StringName> _eventOutputs = new Array<StringName>();
    
    [Export]
    public Array<StringName> PropertyInputs
    {
        get => _propertyInputs;
        set
        {
            _propertyInputs = value;
            EmitChanged();
        }
    }

    [Export]
    public Array<StringName> PropertyOutputs
    {
        get => _propertyOutputs;
        set
        {
            _propertyOutputs = value;
            EmitChanged();
        }
    }

    [Export]
    public Array<StringName> EventInputs
    {
        get => _eventInputs;
        set
        {
            _eventInputs = value;
            EmitChanged();
        }
    }

    [Export]
    public Array<StringName> EventOutputs
    {
        get => _eventOutputs;
        set
        {
            _eventOutputs = value;
            EmitChanged();
        }
    }

    private void SchematicChannelDataOnChanged()
    {
        EmitChanged();
    }

    public override Array<StringName> GetPropertyInputs()
    {
        if (SchematicChannelData != null)
            return PropertyInputs;
        
        return new Array<StringName>();
    }

    public override Array<StringName> GetPropertyOutputs()
    {
        if (SchematicChannelData != null)
            return PropertyOutputs;

        return new Array<StringName>();
    }

    public override Array<StringName> GetInputEvents()
    {
        if (SchematicChannelData != null)
            return EventInputs;

        return new Array<StringName>();
    }

    public override Array<StringName> GetOutputEvents()
    {
        if (SchematicChannelData != null)
            return EventOutputs;

        return new Array<StringName>();
    }
    
    private void SchematicChannelDataOnEventChanged(StringName eventName)
    {
        if (EventOutputs.Contains(eventName) && IsSetup)
            PushEvent(eventName, new EventPushInfo());
    }

    private void SchematicChannelDataOnPropertyChanged(StringName propertyName, Variant value)
    {
        if (SchematicChannelData == null || !IsSetup)
            return;
        
        if (PropertyOutputs.Contains(propertyName))
            PushPropertyUpdate(propertyName, value);
    }

    public override Variant GetPropertyOutput(StringName property)
    {
        if (SchematicChannelData != null && SchematicChannelData.PropertyNames.Contains(property))
            return SchematicChannelData.PropertyValues[property];
        
        return base.GetPropertyOutput(property);
    }

    public override void _OnEventPushed(string eventName, EventPushInfo pushInfo)
    {
        if (!IsSetup)
            return;
        
        if (EventInputs.Contains(eventName) && SchematicChannelData != null && SchematicChannelData.EventNames.Contains(eventName))
            SchematicChannelData.PushEvent(eventName);
        else
            base._OnEventPushed(eventName, pushInfo);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (!IsSetup)
            return;
        
        if (PropertyInputs.Contains(property) && SchematicChannelData != null && SchematicChannelData.PropertyNames.Contains(property))
            SchematicChannelData.PushProperty(property, value);
        else
            base._OnPropertyUpdate(property, value);
    }

    protected override void _Destroy()
    {
        SchematicChannelData = null;
    }
}