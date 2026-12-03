using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Conditional;

[GlobalClass]
[Tool]
public partial class ConditionalNodeEntity : BaseEntity
{
    [InputProperty] [Export] public bool Condition;
    [InputProperty] public Node? A;
    [InputProperty] public Node? B;
    [OutputProperty] public Node? Out;

    public override void _Ready()
    {
        PushPropertyUpdate(PropertyName.Condition, Condition);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Condition)
        {
            Condition = value.AsBool();
            Update();
        }
        else if (property == PropertyName.A)
        {
            A = value.As<Node>();
            Update();
        }
        else if (property == PropertyName.B)
        {
            B = value.As<Node>();
            Update();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private void Update()
    {
        if (Condition)
        {
            Out = A;
        }
        else
        {
            Out = B;
        }

        PushPropertyUpdate(PropertyName.Out);
    }
}