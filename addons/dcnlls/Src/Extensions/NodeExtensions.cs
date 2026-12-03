using System.Threading.Tasks;
using DCNLLS.Collections;
using Godot;

namespace DCNLLS.Extensions;

public static class NodeExtensions
{
    public static Vector3 GetForwardDirection(this Node3D node)
    {
        return Quaternion.FromEuler(node.GlobalRotation) * Vector3.Forward;
    }
    
    public static NativeList<Node> GetNodesInGroup(this Node node, StringName group)
    {
        NativeList<Node> nodes = new NativeList<Node>();
        
        foreach (Node child in node.FindChildren("*"))
        {
            if (child.IsInGroup(group))
                nodes.Add(child);
        }
        
        return nodes;
    }

    public static async Task<int> Popup(this PopupMenu popupMenu, Vector2I position)
    {
        Task<int> result = await Task.WhenAny(GetContextMenuResult(popupMenu, position),
            ContextMenuHidden(popupMenu));

        return result.Result;
    }

    private static async Task<int> ContextMenuHidden(PopupMenu popupMenu)
    {
        await popupMenu.ToSignal(popupMenu, Godot.Popup.SignalName.PopupHide);
        await popupMenu.ToSignal(popupMenu.GetTree(), SceneTree.SignalName.ProcessFrame); // PopupHide is called before IndexPressed
        return -1;
    }

    private static async Task<int> GetContextMenuResult(PopupMenu popupMenu, Vector2I position)
    {
        popupMenu.Popup();
        popupMenu.Position = position;
        Variant[] args = await popupMenu.ToSignal(popupMenu, PopupMenu.SignalName.IndexPressed);
        
        return args[0].AsInt32();
    }

    public static bool IsServer(this Node node)
    {
        if (node.IsInsideTree())
            return node.Multiplayer.IsServer();
        
        return false;
    }
    
    public static void ClearChildren(this Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}