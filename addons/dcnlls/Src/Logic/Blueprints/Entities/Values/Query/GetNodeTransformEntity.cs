using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query;

[GlobalClass]
[Tool]
public partial class GetNodeTransformEntity : BaseEntity
{
    private NodePath _nodePath;
    [Export] [InputProperty] public string NodePath = "";
    
    [OutputProperty] public Node? Node;
    [OutputProperty] public Transform3D NodeTrans = Transform3D.Identity;
    [OutputProperty] public Vector3 NodePos;

    public override void _Ready()
    {
        _nodePath = NodePath;
    }

    protected override void _Process(double delta)
    {
        Update();
    }

    private void Update()
    {
        if (!IsInstanceValid(Node))
        {
            Node = AttachedNode.GetNode(_nodePath);
            PushPropertyUpdate(PropertyName.Node, Node);
        }

        if (Node is Node3D node3D)
        {
            NodeTrans = node3D.GlobalTransform;
            NodePos = node3D.GlobalPosition;
            
            PushPropertyUpdate(PropertyName.NodeTrans, NodeTrans);
            PushPropertyUpdate(PropertyName.NodePos, NodePos);
        }
    }
}