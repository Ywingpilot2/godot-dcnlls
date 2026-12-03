using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query;

[GlobalClass]
[Tool]
public partial class GetSceneOwnerEntity : BaseEntity
{
    [OutputProperty] public Node SceneOwner;

    public override void _Ready()
    {
        SceneOwner = AttachedNode.GetOwnerOrNull<Node>() ?? AttachedNode;
    }
}