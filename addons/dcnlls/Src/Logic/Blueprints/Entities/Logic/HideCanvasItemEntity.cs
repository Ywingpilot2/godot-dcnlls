using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class HideCanvasItemEntity : BaseEntity
{
    [Export] public bool AllowSelf { get; set; } = true;
    [InputProperty] public Node? Node;
    [InputProperty] [Export] public bool Visible;

    public override void _Ready()
    {
        if (ValidPushContext())
        {
            _Update();
        }
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Visible)
        {
            Visible = value.AsBool();
            _Update();
        }
        else if (property == PropertyName.Node)
        {
            Node = value.As<Node>();
            _Update();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    [EventInput]
    public void Show()
    {
        Visible = true;
        _Update();
    }

    [EventInput]
    public void Hide()
    {
        Visible = false;
        _Update();
    }

    private void _Update()
    {
        Node? node = Node;
        if (node == null && AllowSelf)
            node = AttachedNode;

        if (node is CanvasItem item)
        {
            if (Visible)
                item.Show();
            else
                item.Hide();
        }
    }
}