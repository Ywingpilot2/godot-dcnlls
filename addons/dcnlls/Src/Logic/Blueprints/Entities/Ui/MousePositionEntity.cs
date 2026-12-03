using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Ui;

[GlobalClass]
[Tool]
public partial class MousePositionEntity : BaseEntity
{
    [OutputProperty] public Vector2 MousePosition;
    
    protected override void _Process(double delta)
    {
        MousePosition = AttachedNode.GetViewport().GetMousePosition();
        PushPropertyUpdate(PropertyName.MousePosition);
    }
}