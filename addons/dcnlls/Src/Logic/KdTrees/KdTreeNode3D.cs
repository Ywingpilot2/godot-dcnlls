using System;
using DCNLLS.Collections;
using Godot;

namespace DCNLLS.Logic.KdTrees;

[GlobalClass]
public partial class KdTreeNode3D : Node3D
{
    [Export] public StringName IgnoreGroup { get; set; } = "KdTreeIgnore";
    public KdTreeItem KdTreeRoot { get; set; }
    public const int K_DIMENSIONS = 3;
    private readonly NativeDictionary<ulong, KdTreeItem> _items = new NativeDictionary<ulong, KdTreeItem>();
    private readonly NativeDictionary<long, KdTreeItem> _itemsL = new NativeDictionary<long, KdTreeItem>();

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
            return;

        CallDeferred(MethodName.RegenerateTree);
    }

    public virtual void RegenerateTree()
    {
        KdTreeRoot = null;
        _items.Clear();
        _itemsL.Clear();
        foreach (Node child in FindChildren("*", owned:false))
        {
            if (IgnoreGroup != null && child.IsInGroup(IgnoreGroup))
                continue;
            
            if (child is not Node3D node3D)
                continue;

            HandleInsertion(node3D);
        }
    }

    public virtual void ReorganizeTree()
    {
        KdTreeRoot = null;
        foreach (ulong key in _items.Keys)
        {
            Node3D? node = InstanceFromId(key) as Node3D;
            if (node == null || !IsInstanceValid(node) || !node.IsInsideTree())
                continue;
            
            HandleInsertion(node);
        }
    }

    protected virtual void HandleInsertion(Node3D node3D)
    {
        InsertNode(node3D);
    }

    public void InsertNode(Node3D node3D)
    {
        KdTreeItem item = new KdTreeItem();
        item.Position = ToLocal(node3D.GlobalPosition);
        item.NodePath = GetPathTo(node3D);
        item.CachedReference = node3D;
        item.Kdtree = this;
        KdTreeRoot = _InsertNode(KdTreeRoot, item, 0);
        _items[node3D.GetInstanceId()] = item;
        _itemsL[(long)node3D.GetInstanceId()] = item;
    }

    private KdTreeItem _InsertNode(KdTreeItem? root, KdTreeItem item, int depth)
    {
        //using ProfileScope scope = new ProfileScope("InsertNode", Colors.LightGreen);
        if (root == null)
            return item;
        
        int cd = depth % K_DIMENSIONS;
        if (item.Position[cd] <= root.Position[cd])
        {
            root.LeftBranch = _InsertNode(root.LeftBranch, item, depth + 1);
        }
        else
        {
            root.RightBranch = _InsertNode(root.RightBranch, item, depth + 1);
        }
        
        return root;
    }

    /// <summary>
    /// Removes a node from the Kd-tree.
    /// </summary>
    /// <param name="node3D">The node to remove from the tree</param>
    /// <returns>True if the node was found and removed, false if it was not found.</returns>
    public bool RemoveNode(Node3D node3D)
    {
        if (_items.TryGetValue(node3D.GetInstanceId(), out KdTreeItem? item))
        {
            return _RemoveItem(KdTreeRoot, item, 0);
        }

        return false;
    }

    private bool _RemoveItem(KdTreeItem? root, KdTreeItem item, int depth)
    {
        if (root == null)
            return false;

        if (root == item)
        {
            return true;
        }
        
        int cd = depth % K_DIMENSIONS;
        if (item.Position[cd] <= root.Position[cd])
        {
            if (_RemoveItem(root.LeftBranch, item, depth + 1))
            {
                root.LeftBranch = null;
                if (item.LeftBranch != null)
                {
                    _InsertNode(root, item.LeftBranch, depth + 1);
                }
                
                if (item.RightBranch != null)
                {
                    _InsertNode(root, item.RightBranch, depth + 1);
                }
                
                return true;
            }
        }
        else
        {
            if (_RemoveItem(root.RightBranch, item, depth + 1))
            {
                root.LeftBranch = null;
                if (item.LeftBranch != null)
                {
                    _InsertNode(root, item.LeftBranch, depth + 1);
                }
                
                if (item.RightBranch != null)
                {
                    _InsertNode(root, item.RightBranch, depth + 1);
                }
                
                return true;
            }
        }

        return false;
    }

    public Node3D? QueryClosestNode(Vector3 position, Predicate<Node3D>? predicate = null)
    {
        position = ToLocal(position);
        KdTreeItem best = NearestNeighborSearch(KdTreeRoot, KdTreeRoot, position, 0, predicate);
        if (predicate != null && !predicate.Invoke(best.CachedReference))
            return null; // The requested node doesn't meet the predicate condition

        return best.CachedReference;
    }

    public NativeList<Node3D> QueryNodesWithin(Vector3 position, float radius, Predicate<Node3D>? predicate = null)
    {
        //using ProfileScope scope = new ProfileScope("QueryNodesWithin", Colors.Aqua);
        position = ToLocal(position);
        NativeList<KdTreeItem> kdTreeNodes = new NativeList<KdTreeItem>();
        RadiusNeighborSearch(KdTreeRoot, kdTreeNodes, position, radius * radius, 0, predicate);

        NativeList<Node3D> coverIds = new NativeList<Node3D>();
        foreach (KdTreeItem treeNode in kdTreeNodes)
        {
            Node3D? node3D = GetNodeOrNull<Node3D>(treeNode.NodePath);
            if (node3D == null)
                continue;
            
            coverIds.Add(node3D);
        }
        
        return coverIds;
    }

    public Node3D? GetItem(ulong itemId)
    {
        if (_items.TryGetValue(itemId, out KdTreeItem? item))
            return item.CachedReference;
        
        return null;
    }

    public Node3D? GetItem(long itemId)
    {
        if (_itemsL.TryGetValue(itemId, out KdTreeItem? item))
            return item.CachedReference;
        
        return null;
    }

    private void RadiusNeighborSearch(KdTreeItem? current, NativeList<KdTreeItem> found, Vector3 position, float radiusSquared, int depth, Predicate<Node3D>? predicate = null)
    {
        //using ProfileScope scope = new ProfileScope("RadiusNeighborSearch", Colors.Green);
        if (current == null)
        {
            return;
        }
        
        if (current.Position.DistanceSquaredTo(position) < radiusSquared && (predicate == null || predicate.Invoke(GetNode<Node3D>(current.NodePath))))
        {
            found.Add(current);
        }

        if (current.IsLeaf)
        {
            return;
        }
        
        int dimension = depth % K_DIMENSIONS;
        if (position[dimension] <= current.Position[dimension])
        {
            RadiusNeighborSearch(current.LeftBranch, found, position, radiusSquared, depth + 1, predicate);
        }
        else
        {
            RadiusNeighborSearch(current.RightBranch, found, position, radiusSquared, depth + 1, predicate);
        }

        if (Mathf.Abs(position[dimension] - current.Position[dimension]) <= radiusSquared)
        {
            if (position[dimension] <= current.Position[dimension])
            {
                RadiusNeighborSearch(current.RightBranch, found, position, radiusSquared, depth + 1, predicate);
            }
            else
            {
                RadiusNeighborSearch(current.LeftBranch, found, position, radiusSquared, depth + 1, predicate);
            }
        }
    }

    private KdTreeItem NearestNeighborSearch(KdTreeItem? current, KdTreeItem best, Vector3 position, int depth, Predicate<Node3D>? predicate = null)
    {
        if (current == null)
        {
            return best;
        }
        
        if (best.Position.DistanceSquaredTo(position) > current.Position.DistanceSquaredTo(position) 
            && (predicate == null || predicate.Invoke(GetNode<Node3D>(current.NodePath))))
        {
            best = current;
        }

        if (current.IsLeaf)
        {
            return best;
        }
        
        int dimension = depth % K_DIMENSIONS;
        if (position[dimension] <= current.Position[dimension])
        {
            best = NearestNeighborSearch(current.LeftBranch, best, position, depth + 1, predicate);
        }
        else
        {
            best = NearestNeighborSearch(current.RightBranch, best, position, depth + 1, predicate);
        }

        if (Mathf.Abs(position[dimension] - current.Position[dimension]) <= best.Position.DistanceTo(position))
        {
            if (position[dimension] <= current.Position[dimension])
                best = NearestNeighborSearch(current.RightBranch!, best, position, depth + 1, predicate);
            else
                best = NearestNeighborSearch(current.LeftBranch!, best, position, depth + 1, predicate);
        }

        return best;
    }
}