#if TOOLS
using System.Diagnostics;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Logic.Blueprints.Entities.Transient;
using DCNLLS.Networking;
using Godot;
using Godot.Collections;

namespace DCNLLS.Editor;

[Tool]
public partial class RedirectNode : BaseBlueprintGraphNode
{
    public RedirectEntity TemplateValue;
    public override uint Identifier => TemplateValue.Identifier;
    public PortInfo RedirectPort;
    
    [Export] public ColorRect LeftRect;
    [Export] public ColorRect RightRect;
    
    [Export] public Label LeftLabel;
    [Export] public Label RightLabel;
    
    [Export] public Color EventColor = Colors.White;
    [Export] public Color PropertyColor = Colors.Green;

    public override void _Ready()
    {
        if (!IsInEditor)
            return;

        base._Ready();
        RedirectPort = GeneratePort();
        TemplateValue.Changed += TemplateValueOnChanged;
        TemplateValue.SharedData.Changed += PortUpdated;
        
        Size = CustomMinimumSize;
    }
    
    public override void _ExitTree()
    {
        if (TemplateValue != null)
            TemplateValue.Changed -= TemplateValueOnChanged;
    }

    private void TemplateValueOnChanged()
    {
        Debug.Assert(Graph != null, "Graph != null");
        RedirectNode? siblingNode = Graph.GetBlueprintNode(TemplateValue.Sibling) as RedirectNode;
        Debug.Assert(siblingNode != null, "siblingNode != null");
        
        if (siblingNode.TemplateValue.Realm != TemplateValue.Realm)
            siblingNode.TemplateValue.Realm = TemplateValue.Realm;
    }

    private void PortUpdated()
    {
        PortInfo port = GeneratePort();
        if (port.Equals(RedirectPort))
            return;

        Debug.Assert(Graph != null, "Graph != null");
        if (port.Direction != RedirectPort.Direction || port.Kind != RedirectPort.Kind || port.Name != RedirectPort.Name)
        {
            Graph.RemoveConnectionsFrom(TemplateValue.Identifier);
            Graph.RemoveConnectionsTo(TemplateValue.Identifier);
        }
        
        RedirectPort = port;
    }

    public PortInfo GeneratePort()
    {
        PortInfo port = new PortInfo();
        port.PortOwner = Identifier;
        port.Direction = TemplateValue.RedirectDirection;
        
        if (port.Direction == PortDirection.In)
            port.Name = "In";
        else
            port.Name = "Out";

        port.Kind = TemplateValue.ConnectionKind;
        LeftLabel.Text = "Out";
        RightLabel.Text = "In";
        if (port.Kind == ConnectionKind.Property)
        {
            LeftRect.Color = PropertyColor;
            RightRect.Color = PropertyColor;
        }
        else
        {
            LeftRect.Color = EventColor;
            RightRect.Color = EventColor;
        }
        
        if (port.Direction == PortDirection.In)
        {
            LeftLabel.Hide();
            LeftRect.Hide();
            RightRect.Show();
            RightLabel.Show();
            SetSlotEnabledRight(0, false);
            SetSlotEnabledLeft(0, true);
            SetSlotTypeLeft(0, (int)port.Kind);
            SetSlotColorLeft(0, LeftRect.Color);
        }
        else
        {
            LeftLabel.Show();
            LeftRect.Show();
            RightRect.Hide();
            RightLabel.Hide();
            SetSlotEnabledRight(0, true);
            SetSlotEnabledLeft(0, false);
            SetSlotTypeRight(0, (int)port.Kind);
            SetSlotColorRight(0, LeftRect.Color);
        }

        return port;
    }

    public override bool HasInput(StringName inputName)
    {
        return TemplateValue.GetInputEvents().Contains(inputName) || TemplateValue.GetPropertyInputs().Contains(inputName);
    }

    public override bool HasOutput(StringName outputName)
    {
        return TemplateValue.GetOutputEvents().Contains(outputName) || TemplateValue.GetPropertyOutputs().Contains(outputName);
    }

    public override PortInfo GetInput(StringName inputName)
    {
        return RedirectPort;
    }

    public override PortInfo GetOutput(StringName outputName)
    {
        return RedirectPort;
    }

    public override PortInfo GetInput(int idx)
    {
        return RedirectPort;
    }

    public override PortInfo GetOutput(int idx)
    {
        return RedirectPort;
    }

    public override Realm GetInputRealm(StringName inputName)
    {
        return TemplateValue.Realm;
    }

    public override Realm GetOutputRealm(StringName outputName)
    {
        return TemplateValue.Realm;
    }

    public override int GetInputIdx(StringName inputName)
    {
        return 0;
    }

    public override int GetOutputIdx(StringName outputName)
    {
        return 0;
    }

    public override Array<PortInfo> GetInputs()
    {
        if (RedirectPort.Direction != PortDirection.In)
            return new Array<PortInfo>();
        
        return [RedirectPort];
    }

    public override Array<PortInfo> GetOutputs()
    {
        if (RedirectPort.Direction != PortDirection.Out)
            return new Array<PortInfo>();
        
        return [RedirectPort];
    }

    public override EntityFlags GetFlags() => TemplateValue.Flags;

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