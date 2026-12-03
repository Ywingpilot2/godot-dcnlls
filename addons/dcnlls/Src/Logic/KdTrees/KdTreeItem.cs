using Godot;

namespace DCNLLS.Logic.KdTrees;

public record KdTreeItem
{
    public KdTreeNode3D Kdtree;
    [Export] public Vector3 Position;
    [Export] public NodePath NodePath;
    
    [Export] public KdTreeItem? LeftBranch;
    [Export] public KdTreeItem? RightBranch;
    
    public bool IsLeaf => LeftBranch == null && RightBranch == null;
    public Node3D CachedReference;
}