#if TOOLS
using System.Diagnostics;
using DCNLLS.Extensions;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Networking;
using Godot;
using Godot.Collections;

namespace DCNLLS.Editor;

public abstract partial class BaseBlueprintGraphNode : GraphNode
{
    public BlueprintGraphEditor? Graph
    {
        get
        {
            Node parent = GetParent();
            if (parent is BlueprintGraphEditor editor)
                return editor;
            
            return null;
        }
    }
    
    public bool IsInEditor => Graph is { IsEditor: true };
    public abstract uint Identifier { get; }
    public PopupMenu PopupMenu { get; set; }

    public override void _Ready()
    {
        if (!IsInEditor)
            return;
        
        PopupMenu = new PopupMenu();
        foreach (string item in GetPopupMenuItems())
        {
            PopupMenu.AddItem(item);
        }
        
        AddChild(PopupMenu);
    }

    public virtual Array<string> GetPopupMenuItems()
    {
        Array<string> items = new Array<string>();
        items.Add("Add Comment");
        items.Add("Delete");
        
        return items;
    }

    public override async void _GuiInput(InputEvent inputEvent)
    {
        if (!IsInEditor)
            return;
        
        Debug.Assert(Graph != null);
        if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }
            && ((Graph.Selection.Contains(new NodePath(Name)) && Graph.Selection.Count == 1) || Graph.Selection.Count == 0))
        {
            if (!Graph.Selection.Contains(new NodePath(Name)))
                Graph.SetSelected(this);
            
            AcceptEvent();
            int result = await PopupMenu.Popup(DisplayServer.MouseGetPosition());
            if (result == -1)
                return;
            
            string itemName = PopupMenu.GetItemText(result);
            PopupMenuItem(itemName);
        }
    }

    protected virtual void PopupMenuItem(string itemName)
    {
        switch (itemName)
        {
            case "Delete":
            {
                Graph?.RemoveBlueprintNode(new NodePath(Name));
            } break;
            case "Add Comment":
            {
                Graph?.AddComment();
            } break;
        }
    }

    public abstract bool HasInput(StringName inputName);
    public abstract bool HasOutput(StringName outputName);
    
    public abstract PortInfo GetInput(StringName inputName);
    public abstract PortInfo GetOutput(StringName outputName);
    
    public abstract PortInfo GetInput(int idx);
    public abstract PortInfo GetOutput(int idx);
    
    public abstract Realm GetInputRealm(StringName inputName);
    public abstract Realm GetOutputRealm(StringName outputName);
    
    public abstract int GetInputIdx(StringName inputName);
    public abstract int GetOutputIdx(StringName outputName);
    
    public abstract Array<PortInfo> GetInputs();
    public abstract Array<PortInfo> GetOutputs();
    public virtual EntityFlags GetFlags() => EntityFlags.None;

    public virtual void SetFlags(EntityFlags flags)
    {
    }

    public virtual void SaveTransientData()
    {
        
    }

    public virtual void OnConnectionRemovedTo(StringName name)
    {
        
    }
    
    public virtual void OnConnectionRemovedFrom(StringName name)
    {
    }

    public virtual void OnConnectionAddedTo(StringName name)
    {
    }

    public virtual void OnConnectionAddedFrom(StringName name)
    {
    }
    
    public virtual void OnConnectionRemappedTo(StringName name)
    {
    }

    public virtual void OnConnectionRemappedFrom(StringName name)
    {
    }

    public virtual void OnPreRemove()
    {
    }
}
#endif