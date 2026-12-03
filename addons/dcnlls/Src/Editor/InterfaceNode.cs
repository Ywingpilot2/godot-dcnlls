#if TOOLS
using Godot;
using System;
using System.Collections.Generic;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Logic.Blueprints.Interface;
using DCNLLS.Networking;
using Godot.Collections;

namespace DCNLLS.Editor;

[Tool]
public partial class InterfaceNode : BaseBlueprintGraphNode
{
    [Export] public ColorRect LeftRect;
    [Export] public ColorRect RightRect;
    
    [Export] public Label LeftLabel;
    [Export] public Label RightLabel;
    
    [Export] public Color EventColor = Colors.White;
    [Export] public Color PropertyColor = Colors.Green;
    
    public InterfaceEntity TemplateValue;
    public InterfaceItem TemplateSubItem;
    public override uint Identifier => TemplateValue.Identifier;
    
    public StringName InterfaceName;
    public PortDirection Direction;
    public ConnectionKind ConnectionKind;
    public PortInfo PortInfo;

    public override void _Ready()
    {
        base._Ready();
        if (IsInEditor)
        {
            Setup();
            TemplateSubItem.Changed += TemplateSubItemOnChanged;
        }
    }

    private void TemplateSubItemOnChanged()
    {
        if (!IsInEditor || Graph == null ||  TemplateSubItem == null || TemplateValue == null)
            return;

        void RemoveConnectionsToThis()
        {
            if (Direction == PortDirection.Out)
                Graph.RemoveConnectionsFrom(Identifier, InterfaceName);
            else
                Graph.RemoveConnectionsTo(Identifier, InterfaceName);
        }
        
        if (TemplateSubItem.Kind != ConnectionKind || TemplateSubItem.Direction != Direction.Opposite() || InterfaceName != TemplateSubItem.InterfaceName)
        {
            RemoveConnectionsToThis();
        }

        Setup();
    }
    
    public override void _ExitTree()
    {
        if (TemplateValue != null)
            TemplateSubItem.Changed -= TemplateSubItemOnChanged;
    }

    private void Setup()
    {
        if (!IsInEditor || TemplateSubItem == null || TemplateValue == null || Graph == null)
            return;

        InterfaceName = TemplateSubItem.InterfaceName;
        ConnectionKind = TemplateSubItem.Kind;
        Direction = TemplateSubItem.Direction.Opposite();
        
        PortInfo = new PortInfo()
        {
            Name = InterfaceName,
            Direction = Direction,
            Kind = ConnectionKind,
            PortOwner = Identifier
        };

        LeftLabel.Text = InterfaceName;
        RightLabel.Text = InterfaceName;
        if (Direction == PortDirection.In)
        {
            LeftLabel.Hide();
            LeftRect.Hide();
            RightRect.Show();
            RightLabel.Show();
            SetSlotEnabledRight(0, false);
            SetSlotEnabledLeft(0, true);
            SetSlotTypeLeft(0, (int)ConnectionKind);
        }
        else
        {
            LeftLabel.Show();
            LeftRect.Show();
            RightRect.Hide();
            RightLabel.Hide();
            SetSlotEnabledRight(0, true);
            SetSlotEnabledLeft(0, false);
            SetSlotTypeRight(0, (int)ConnectionKind);
        }
            
        switch (ConnectionKind)
        {
            case ConnectionKind.Property:
            {
                LeftRect.Color = PropertyColor;
                RightRect.Color = PropertyColor;
                    
                if (IsSlotEnabledLeft(0))
                    SetSlotColorLeft(0, PropertyColor);
                else
                    SetSlotColorRight(0, PropertyColor);
            } break;
            case ConnectionKind.Event:
            {
                LeftRect.Color = EventColor;
                RightRect.Color = EventColor;
                    
                if (IsSlotEnabledLeft(0))
                    SetSlotColorLeft(0, EventColor);
                else
                    SetSlotColorRight(0, EventColor);
            } break;
            case ConnectionKind.None:
            default:
                throw new ArgumentOutOfRangeException();
        }
            
        Size = CustomMinimumSize;
    }
    

    public override bool HasInput(StringName inputName)
    {
        return inputName == PortInfo.Name;
    }

    public override bool HasOutput(StringName outputName)
    {
        return outputName == PortInfo.Name;
    }

    public override PortInfo GetInput(StringName inputName)
    {
        if (inputName == PortInfo.Name && PortInfo.Direction == PortDirection.In)
            return PortInfo;

        throw new KeyNotFoundException();
    }

    public override PortInfo GetOutput(StringName outputName)
    {
        if (outputName == PortInfo.Name && PortInfo.Direction == PortDirection.Out)
            return PortInfo;

        throw new KeyNotFoundException();
    }

    public override PortInfo GetInput(int idx)
    {
        if (idx == PortInfo.Index && PortInfo.Direction == PortDirection.In)
            return PortInfo;

        throw new IndexOutOfRangeException();
    }

    public override PortInfo GetOutput(int idx)
    {
        if (idx == PortInfo.Index && PortInfo.Direction == PortDirection.Out)
            return PortInfo;

        throw new IndexOutOfRangeException();
    }

    public override Realm GetInputRealm(StringName inputName)
    {
        return TemplateSubItem.ExpectedRealm;
    }

    public override Realm GetOutputRealm(StringName outputName)
    {
        return TemplateSubItem.ExpectedRealm;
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
        Array<PortInfo> ports = new Array<PortInfo>();
        if (PortInfo.Direction == PortDirection.In)
            ports.Add(PortInfo);
        
        return ports;
    }

    public override Array<PortInfo> GetOutputs()
    {
        Array<PortInfo> ports = new Array<PortInfo>();
        if (PortInfo.Direction == PortDirection.Out)
            ports.Add(PortInfo);
        
        return ports;
    }

    public override EntityFlags GetFlags() => TemplateValue.Flags;

    public override void SetFlags(EntityFlags flags)
    {
        TemplateValue.Flags = flags;
    }

    public override void SaveTransientData()
    {
        TemplateSubItem.TransientData.Position = PositionOffset;
    }
}

#endif