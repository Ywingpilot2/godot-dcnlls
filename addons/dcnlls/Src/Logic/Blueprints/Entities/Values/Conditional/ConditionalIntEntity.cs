using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Conditional;

[GlobalClass]
[Tool]
public partial class ConditionalIntEntity : BaseEntity
{
    [InputProperty] [Export] public bool Condition;
    [InputProperty] [Export] public int A;
    [InputProperty] [Export] public int B;
    [OutputProperty] public int Out;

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
            A = value.AsInt32();
            Update();
        }
        else if (property == PropertyName.B)
        {
            B = value.AsInt32();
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