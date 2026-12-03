using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class CastNodeEntity : BaseEntity
{
    [InputProperty] public Node? Node;
    [OutputProperty] public CanvasItem? CanvasItem;
    [OutputProperty] public Control? Control;
    [OutputProperty] public Node3D? Node3D;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        base._OnPropertyUpdate(property, value);
        if (property == PropertyName.Node)
        {
            CanvasItem = Node as CanvasItem;
            PushPropertyUpdate(PropertyName.CanvasItem);
            
            Control = Node as Control;
            PushPropertyUpdate(PropertyName.Control);
            
            Node3D = Node as Node3D;
            PushPropertyUpdate(PropertyName.Node3D);
        }
    }
}