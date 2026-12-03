using System.Collections.Generic;
using DCNLLS.Editor;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Interface;
using DCNLLS.Networking;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities;

[GlobalClass]
[Tool]
public sealed partial class InterfaceEntity : BaseEntity
{
    [Export]
    public InterfaceItem[] InterfaceItems
    {
        get;
        set
        {
            foreach (InterfaceItem item in field)
            {
                item.Changed -= EmitChanged;
            }
            
            field = value;

            foreach (InterfaceItem item in value)
            {
                item.Changed += EmitChanged;
            }
            EmitChanged();
        }
    } = [];

    public InterfaceEntity()
    {
        Realm = Realm.ClientAndServer;
    }

#if TOOLS
    public override Realm GetPropInputRealm(StringName name)
    {
        InterfaceItem? item = GetInterfaceItem(name, ConnectionKind.Property, PortDirection.In);
        if (item != null)
            return item.ExpectedRealm;
        
        return Realm.ClientAndServer;
    }

    public override Realm GetPropOutputRealm(StringName name)
    {
        InterfaceItem? item = GetInterfaceItem(name, ConnectionKind.Property, PortDirection.Out);
        if (item != null)
            return item.ExpectedRealm;
        
        return Realm.ClientAndServer;
    }

    public override Realm GetEventInputRealm(StringName name)
    {
        InterfaceItem? item = GetInterfaceItem(name, ConnectionKind.Event, PortDirection.In);
        if (item != null)
            return item.ExpectedRealm;
        
        return Realm.ClientAndServer;
    }

    public override Realm GetEventOutputRealm(StringName name)
    {
        InterfaceItem? item = GetInterfaceItem(name, ConnectionKind.Property, PortDirection.In);
        if (item != null)
            return item.ExpectedRealm;
        
        return Realm.ClientAndServer;
    }
#endif

    public IEnumerable<InterfaceItem> GetInterfaceItems(ConnectionKind kind, PortDirection direction)
    {
        foreach (InterfaceItem item in InterfaceItems)
        {
            if (item.Kind != kind)
                continue;
            
            if (item.Direction == direction)
                yield return item;
        }
    }

    public InterfaceItem? GetInterfaceItem(StringName name, ConnectionKind kind, PortDirection direction)
    {
        foreach (InterfaceItem item in GetInterfaceItems(kind, direction))
        {
            if (item.InterfaceName == name)
                return item;
        }
        
        return null;
    }

    public Array<InterfaceItem> GetAllItems()
    {
        Array<InterfaceItem> items = new Array<InterfaceItem>(InterfaceItems);
        
        return items;
    }

    public override Array<StringName> GetPropertyInputs()
    {
        Array<StringName> inputs = new Array<StringName>();
        
        foreach (InterfaceItem interfaceItem in InterfaceItems)
        {
            if (interfaceItem.Kind != ConnectionKind.Property)
                continue;
            
            if (interfaceItem.Direction == PortDirection.Out)
                inputs.Add(interfaceItem.InterfaceName);
        }
        
        return inputs;
    }

    public override Array<StringName> GetPropertyOutputs()
    {
        Array<StringName> outputs = new Array<StringName>();
        
        foreach (InterfaceItem interfaceItem in InterfaceItems)
        {
            if (interfaceItem.Kind != ConnectionKind.Property)
                continue;
            
            if (interfaceItem.Direction == PortDirection.In)
                outputs.Add(interfaceItem.InterfaceName);
        }
        
        return outputs;
    }

    public override Array<StringName> GetInputEvents()
    {
        Array<StringName> outputs = new Array<StringName>();
        foreach (InterfaceItem item in InterfaceItems)
        {
            if (item.Kind != ConnectionKind.Event)
                continue;
            
            if (item.Direction == PortDirection.Out)
                outputs.Add(item.InterfaceName);
        }

        return outputs;
    }
    
    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> inputs = new Array<StringName>();
        foreach (InterfaceItem item in InterfaceItems)
        {
            if (item.Kind != ConnectionKind.Event)
                continue;
            
            if (item.Direction == PortDirection.In)
                inputs.Add(item.InterfaceName);
        }

        return inputs;
    }

    public void SetInputProperty(StringName name, Variant value)
    {
        foreach (InterfaceItem interfaceItem in InterfaceItems)
        {
            if (interfaceItem.Kind != ConnectionKind.Property)
                continue;
            
            if (interfaceItem.Direction != PortDirection.In)
                continue;
            
            if (interfaceItem.InterfaceName != name)
                continue;
            
            interfaceItem.Value = value;
            PushPropertyUpdate(name, value);
            return;
        }
    }

    public void SetInputPropertyIfChanged(StringName name, Variant value)
    {
        InterfaceItem? inputProperty = GetInterfaceItem(name, ConnectionKind.Property, PortDirection.In);
        if (inputProperty == null)
            return;
        
        if (!Equals(value.Obj, inputProperty.Value.Obj))
            SetInputProperty(name, value);
    }

    public override Variant GetPropertyOutput(StringName property)
    {
        foreach (InterfaceItem interfaceItem in InterfaceItems)
        {
            if (interfaceItem.Kind != ConnectionKind.Property)
                continue;
            
            if (interfaceItem.Direction != PortDirection.In)
                continue;
            
            if (interfaceItem.InterfaceName != property)
                continue;
            
            return interfaceItem.Value;
        }
        
        return base.GetPropertyOutput(property);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        foreach (InterfaceItem interfaceItem in InterfaceItems)
        {
            if (interfaceItem.Kind != ConnectionKind.Property)
                continue;
            
            if (interfaceItem.Direction != PortDirection.In)
                continue;
            
            if (interfaceItem.InterfaceName != property)
                continue;
            
            interfaceItem.Value = value;
            return;
        }
    }

    public override void _OnEventPushed(string eventName, EventPushInfo pushInfo)
    {
        Blueprint.PushOutputEvent(eventName);
    }
}