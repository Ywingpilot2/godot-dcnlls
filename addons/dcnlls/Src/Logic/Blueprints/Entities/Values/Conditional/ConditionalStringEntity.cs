using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Conditional;

[GlobalClass]
[Tool]
public partial class ConditionalStringEntity : BaseEntity
{
    [InputProperty] [Export] public bool Condition;
    [InputProperty] [Export] public string A = "";
    [InputProperty] [Export] public string B = "";
    [OutputProperty] public string Out = "";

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
            A = value.AsString();
            Update();
        }
        else if (property == PropertyName.B)
        {
            B = value.AsString();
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