using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Conditional;

[GlobalClass]
[Tool]
public partial class ConditionalColorEntity : BaseEntity
{
    [InputProperty] [Export] public bool Condition;
    [InputProperty] [Export] public Color A;
    [InputProperty] [Export] public Color B;
    [OutputProperty] public Color Out;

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
            A = value.AsColor();
            Update();
        }
        else if (property == PropertyName.B)
        {
            B = value.AsColor();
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