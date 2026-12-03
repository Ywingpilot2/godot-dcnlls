using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Conditional;

[GlobalClass]
public partial class ConditionalFloatEntity : BaseEntity
{
    [InputProperty] [Export] public bool Condition;
    [InputProperty] [Export] public float A;
    [InputProperty] [Export] public float B;
    [OutputProperty] public float Out;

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
            A = value.AsSingle();
            Update();
        }
        else if (property == PropertyName.B)
        {
            B = value.AsSingle();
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