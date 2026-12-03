using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class PropertyChangeListenerEntity : BaseEntity
{
    [InputProperty] public Variant In;

    public override Array<StringName> GetOutputEvents()
    {
        return ["PropertyChanged"];
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            In = value;
            PushEvent("PropertyChanged", new EventPushInfo());
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}