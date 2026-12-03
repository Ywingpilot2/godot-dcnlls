using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values;

[GlobalClass]
[Tool]
public partial class ColorEntity : BaseEntity
{
    [Export] [InputProperty] [OutputProperty] public Color Value;

    public override void _Ready()
    {
        _OnPropertyUpdate(PropertyName.Value, Value);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Value)
        {
            Value = value.As<Color>();
            PushPropertyUpdate(PropertyName.Value, value);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}