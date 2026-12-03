#if TOOLS
using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using DCNLLS.Logic.Blueprints;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Networking;
using Godot.Collections;

namespace DCNLLS.Editor;

[Tool]
public partial class EntityNode : BaseBlueprintGraphNode
{
    [Export] public Control PortTemplate;
    [Export] public Color EventColor = Colors.White;
    [Export] public Color PropertyColor = Colors.Green;
    [Export] public Control? HeaderTemplate;
    [Export] public Label? TitleLabel;
    [Export] public Label? DescriptionLabel;

    [Export] public Color InactiveIconColor;
    [Export] public Color ActiveIconColor;
    [Export] public Control NetworkedIcon;
    [Export] public Control ClientIcon;
    [Export] public Control ServerIcon;
    
    public override uint Identifier => TemplateValue!.Identifier;
    
    public BaseEntity? TemplateValue;
    public BlueprintGraphEditor Graph => GetParent<BlueprintGraphEditor>();

    private Array<Control> _portLayers = new Array<Control>();
    
    private Dictionary<StringName, PortInfo> _inputCache = new Dictionary<StringName, PortInfo>();
    private Array<PortInfo> _inputs = new Array<PortInfo>();
	
    private Dictionary<StringName, PortInfo> _outputCache = new Dictionary<StringName, PortInfo>();
    private Array<PortInfo> _outputs = new Array<PortInfo>();
	
    private int _inputCount = 0;
    private int _outputCount = 0;

    public override void _Ready()
    {
	    if (GetParent() is not BlueprintGraphEditor)
		    return;
	    
	    if (!Graph.IsEditor)
		    return;
	    base._Ready();
	    
	    RemoveChild(PortTemplate);
	    if (TemplateValue != null)
	    {
		    if (TitleLabel != null)
				TitleLabel.Text = TemplateValue.GetType().Name;
		    
		    LoadPorts();
		    TemplateValue.Changed += TemplateValueOnChanged;

		    if (Graph.EditedBlueprint.Flags.HasFlag(BlueprintFlags.Networked))
		    {
			    if (TemplateValue.Realm.IsServer())
			    {
				    ServerIcon.Modulate = ActiveIconColor;
			    }

			    if (TemplateValue.Realm.IsClient())
			    {
				    ClientIcon.Modulate = ActiveIconColor;
			    }
		    }
	    }
	    
	    HBoxContainer titleBar = GetTitlebarHBox();
	    foreach (Node child in titleBar.GetChildren())
	    {
		    if (child is Control control)
			    control.Hide();
	    }
	    
	    if (HeaderTemplate != null)
	    {
		    RemoveChild(HeaderTemplate);
		    titleBar.AddChild(HeaderTemplate);
	    }
    }

    public override void _ExitTree()
    {
	    if (TemplateValue != null)
		    TemplateValue.Changed -= TemplateValueOnChanged;
    }

    public override void _Process(double delta)
    {
	    if (TemplateValue == null || GetParent() is not BlueprintGraphEditor || DescriptionLabel == null)
		    return;
	    
	    string subHeader = TemplateValue.GetSubHeader();
	    if (string.IsNullOrEmpty(subHeader))
	    {
		    DescriptionLabel.Hide();
	    }
	    else
	    {
		    DescriptionLabel.Text = subHeader;
		    DescriptionLabel.Show();
	    }
    }

    private void TemplateValueOnChanged()
    {
	    if (TemplateValue == null)
		    return;
	    
	    Array<StringName> propertyInputs = TemplateValue.GetPropertyInputs();
	    Array<StringName> eventInputs = TemplateValue.GetInputEvents();
	    
	    foreach (PortInfo portInfo in _inputs.Duplicate())
	    {
		    if (portInfo.Kind == ConnectionKind.Event)
		    {
			    if (eventInputs.All(name => name != portInfo.Name))
				    RemovePort(portInfo.Name, PortDirection.In);
		    }
		    else if (portInfo.Kind == ConnectionKind.Property)
		    {
			    if (propertyInputs.All(name => name != portInfo.Name))
				    RemovePort(portInfo.Name, PortDirection.In);
		    }
	    }
	    
	    Array<StringName> propertyOutputs = TemplateValue.GetPropertyOutputs();
	    Array<StringName> eventOutputs = TemplateValue.GetOutputEvents();
	    foreach (PortInfo portInfo in _outputs.Duplicate())
	    {
		    if (portInfo.Kind == ConnectionKind.Event)
		    {
			    if (eventOutputs.All(name => name != portInfo.Name))
				    RemovePort(portInfo.Name, PortDirection.Out);
		    }
		    else if (portInfo.Kind == ConnectionKind.Property)
		    {
			    if (propertyOutputs.All(name => name != portInfo.Name))
				    RemovePort(portInfo.Name, PortDirection.Out);
		    }
	    }
	    
	    LoadPorts();

	    foreach (BaseConnection connection in Graph.GetConnectionsFrom(this))
	    {
		    Graph.DetermineRealmConnection(connection);
	    }

	    foreach (BaseConnection connection in Graph.GetConnectionsTo(this))
	    {
		    Graph.DetermineRealmConnection(connection);
	    }
	    
	    NetworkedIcon.Modulate = InactiveIconColor;
	    ClientIcon.Modulate = InactiveIconColor;
	    ServerIcon.Modulate = InactiveIconColor;
	    
	    if (TemplateValue.Realm.IsServer())
	    {
		    ServerIcon.Modulate = ActiveIconColor;
	    }

	    if (TemplateValue.Realm.IsClient())
	    {
		    ClientIcon.Modulate = ActiveIconColor;
	    }
    }

    private void LoadPorts()
    {
	    Array<StringName> inputProps = TemplateValue.Call(BaseEntity.MethodName.GetPropertyInputs).AsGodotArray<StringName>();
	    foreach (StringName inputProp in inputProps)
	    {
		    if (HasInput(inputProp))
			    continue;
		    
		    AddPort(inputProp, PortDirection.In, ConnectionKind.Property, TemplateValue.GetPropertyInputType(inputProp));
	    }
	    
	    Array<StringName> outputProps = TemplateValue.Call(BaseEntity.MethodName.GetPropertyOutputs).AsGodotArray<StringName>();
	    foreach (StringName outputProp in outputProps)
	    {
		    if (HasOutput(outputProp))
			    continue;
		    
		    AddPort(outputProp, PortDirection.Out, ConnectionKind.Property, TemplateValue.GetPropertyOutputType(outputProp));
	    }
	    
	    Array<StringName> inputEvents = TemplateValue.Call(BaseEntity.MethodName.GetInputEvents).AsGodotArray<StringName>();
	    foreach (StringName inputEvent in inputEvents)
	    {
		    if (HasInput(inputEvent))
			    continue;
		    
		    AddPort(inputEvent, PortDirection.In, ConnectionKind.Event);
	    }
	    
	    Array<StringName> outputEvents = TemplateValue.Call(BaseEntity.MethodName.GetOutputEvents).AsGodotArray<StringName>();
	    foreach (StringName outputEvent in outputEvents)
	    {
		    if (HasOutput(outputEvent))
			    continue;
		    
		    AddPort(outputEvent, PortDirection.Out, ConnectionKind.Event);
	    }
    }

    public void AddPort(string name, PortDirection direction, ConnectionKind kind, string type = "")
    {
	    int idx = 0;
	    if (direction == PortDirection.In)
	    {
		    if (HasInput(name))
		    {
			    GD.PrintErr($"Node {Name} already has an input called {name}");
			    return;
		    }
			
		    idx = _inputCount;
	    }
	    else
	    {
		    if (HasOutput(name))
		    {
			    GD.PrintErr($"Node {Name} already has an output called {name}");
			    return;
		    }
			
		    idx = _outputCount;
	    }
		
	    if (_portLayers.Count <= idx)
	    {
		    Control layer = (Control)PortTemplate.Duplicate();
		    _portLayers.Add(layer);
		    AddChild(layer);
		    idx = _portLayers.Count - 1; // safety catch in case idx is still too high
		    _portLayers[idx].Show();
	    }

	    Label label;
	    Color color = EventColor;
	    if (kind == ConnectionKind.Property)
		    color = PropertyColor;
	    
	    if (direction == PortDirection.In)
	    {
		    label = _portLayers[idx].GetNode<Label>("InPort");
		    SetSlotEnabledLeft(idx, true);
		    SetSlotTypeLeft(idx, (int)kind);
		    SetSlotColorLeft(idx, color);
		    _inputCount++;
	    }
	    else
	    {
		    label = _portLayers[idx].GetNode<Label>("OutPort");
		    SetSlotEnabledRight(idx, true);
		    SetSlotTypeRight(idx, (int)kind);
		    SetSlotColorRight(idx, color);
			
		    _outputCount++;
	    }
		
	    label.Text = name;
	    label.Show();

	    PortInfo portInfo = new PortInfo { Direction = direction, Index = idx, Name = name, PortType = type, PortOwner = Identifier, Kind = kind};
	    if (direction == PortDirection.In)
	    {
		    _inputCache.Add(name, portInfo);
		    _inputs.Add(portInfo);
	    }
	    else
	    {
		    _outputCache.Add(name, portInfo);
		    _outputs.Add(portInfo);
	    }
    }
    
    public void RemovePort(StringName name, PortDirection direction)
    {
        PortInfo port;
        
        if (direction == PortDirection.In && HasInput(name))
        {
            port = GetInput(name);
        }
        else if (direction == PortDirection.Out && HasOutput(name))
        {
            port = GetOutput(name);
        }
        else
        {
            GD.PrintErr($"Node {Name} tried to remove a port called {name}");
            return;
        }

        Control layer = _portLayers[port.Index];
        if (direction == PortDirection.In)
        {
            Graph.RemoveConnectionsTo(Identifier, port.Name);
            
            layer.GetNode<Label>("InPort").Hide();
            SetSlotEnabledLeft(port.Index, false);
            _inputCache.Remove(name);
            _inputs.Remove(port);
            _inputCount--;
        }
        else
        {
            Graph.RemoveConnectionsFrom(Identifier, port.Name);
            
            layer.GetNode<Label>("OutPort").Hide();
            SetSlotEnabledRight(port.Index, false);
            _outputCache.Remove(name);
            _outputs.Remove(port);
            _outputCount--;
        }

        if (!IsSlotEnabledLeft(port.Index) && !IsSlotEnabledRight(port.Index))
        {
            ClearSlot(port.Index);
            RemoveChild(layer);
            _portLayers.Remove(layer);
            layer.QueueFree();
            Size = GetCombinedMinimumSize();
        }
        
         // TODO: The way we are doing this rn means that, for a single frame, we can have invalid indexes
        UpdateIndexes();
    }

    private void UpdateIndexes()
    {
        for (int i = 0; i < _inputs.Count; i++)
        {
            if (_inputs[i].Index == i)
                continue;

            PortInfo port = _inputs[i];
            Graph.RemapConnections(Identifier, port.Name, port.Index, i, PortDirection.In);
            SetSlotEnabledLeft(port.Index, false);

            if (port.Index < _portLayers.Count)
            {
	            if (!IsSlotEnabledLeft(port.Index) && !IsSlotEnabledRight(port.Index))
	            {
		            ClearSlot(port.Index);
		            _portLayers[port.Index].QueueFree();
		            RemoveChild(_portLayers[port.Index]);
		            _portLayers.RemoveAt(port.Index);
		            Size = GetCombinedMinimumSize();
	            }
            }
            
            Label label = _portLayers[i].GetNode<Label>("InPort");
            label.Text = port.Name;
            label.Show();
            
            _inputs[i].Index = i;
            
            SetSlotEnabledLeft(i, true);
            SetSlotTypeLeft(i, (int)port.Kind);
            if (port.Kind == ConnectionKind.Property)
	            SetSlotColorLeft(i, PropertyColor);
            else
	            SetSlotColorLeft(i, EventColor);
        }

        for (int i = 0; i < _outputs.Count; i++)
        {
	        if (_outputs[i].Index == i)
		        continue;

	        PortInfo port = _outputs[i];
	        Graph.RemapConnections(Identifier, port.Name, port.Index, i, PortDirection.Out);
	        SetSlotEnabledRight(port.Index, false);

	        if (port.Index < _portLayers.Count)
	        {
		        if (!IsSlotEnabledLeft(port.Index) && !IsSlotEnabledRight(port.Index))
		        {
			        ClearSlot(port.Index);
			        _portLayers[port.Index].QueueFree();
			        RemoveChild(_portLayers[port.Index]);
			        _portLayers.RemoveAt(port.Index);
			        Size = GetCombinedMinimumSize();
		        }
	        }
            
	        Label label = _portLayers[i].GetNode<Label>("OutPort");
	        label.Text = port.Name;
	        label.Show();
            
	        _outputs[i].Index = i;
	        
	        SetSlotEnabledRight(i, true);
	        SetSlotTypeRight(i, (int)port.Kind);
	        if (port.Kind == ConnectionKind.Property)
		        SetSlotColorRight(i, PropertyColor);
	        else
		        SetSlotColorRight(i, EventColor);
        }
    }
    
    public override bool HasInput(StringName inputName) => _inputCache.ContainsKey(inputName);
    public override bool HasOutput(StringName outputName) => _outputCache.ContainsKey(outputName);
	
    public override PortInfo GetInput(StringName inputName) => _inputCache[inputName];
    public override PortInfo GetOutput(StringName outputName) => _outputCache[outputName];
	
    public override PortInfo GetInput(int idx) =>  _inputs[idx];
    public override PortInfo GetOutput(int idx) =>  _outputs[idx];
    public override Realm GetInputRealm(StringName inputName)
    {
	    Debug.Assert(TemplateValue != null);
	    PortInfo port = GetInput(inputName);
	    switch (port.Kind)
	    {
		    case ConnectionKind.Property:
		    {
			    return TemplateValue.GetPropInputRealm(inputName);
		    } break;
		    case ConnectionKind.Event:
		    {
			    return TemplateValue.GetEventInputRealm(inputName);
		    } break;
		    case ConnectionKind.None:
		    default:
			    throw new ArgumentOutOfRangeException();
	    }
    }

    public override Realm GetOutputRealm(StringName outputName)
    {
	    Debug.Assert(TemplateValue != null);
	    PortInfo port = GetOutput(outputName);
	    switch (port.Kind)
	    {
		    case ConnectionKind.Property:
		    {
			    return TemplateValue.GetPropOutputRealm(outputName);
		    } break;
		    case ConnectionKind.Event:
		    {
			    return TemplateValue.GetEventOutputRealm(outputName);
		    } break;
		    case ConnectionKind.None:
		    default:
			    throw new ArgumentOutOfRangeException();
	    }
    }

    public override int GetInputIdx(StringName inputName) => _inputCache[inputName].Index;
    public override int GetOutputIdx(StringName outputName) => _outputCache[outputName].Index;

    public override Array<PortInfo> GetInputs() => _inputs.Duplicate();
    public override Array<PortInfo> GetOutputs() => _outputs.Duplicate();

    public override EntityFlags GetFlags() => TemplateValue!.Flags;
    public override void SetFlags(EntityFlags flags)
    {
	    TemplateValue.Flags = flags;
    }

    public override void SaveTransientData()
    {
	    TemplateValue.TransientData.Position = PositionOffset;
    }
}

#endif