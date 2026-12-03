using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query;

[GlobalClass]
[Tool]
public partial class GetNodeEntity : BaseEntity
{
    [Export] public bool AutoUpdate { get; set; } = true;
    private NodePath _nodePath;
    [Export] [InputProperty] public string NodePath = "";
    [OutputProperty] public Node? Node;

    public override void _Ready()
    {
        _nodePath = NodePath;
        if (ValidPushContext())
        {
            In();
        }
    }

#if TOOLS
    public override string GetSubHeader()
    {
        return NodePath;
    }
#endif

    [EventInput]
    public void In()
    {
        Node = AttachedNode.GetNode(_nodePath);
        PushPropertyUpdate(PropertyName.Node);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.NodePath)
        {
            NodePath = value.AsString();
            _nodePath = NodePath;
            
            if (AutoUpdate)
                In();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}