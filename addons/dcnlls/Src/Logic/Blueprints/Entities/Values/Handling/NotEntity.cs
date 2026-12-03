using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class NotEntity : BaseEntity
{
    [InputProperty] public bool In;
    [OutputProperty] public bool Out;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            In = value.AsBool();
            Out = !In;
            PushPropertyUpdate(PropertyName.Out);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}