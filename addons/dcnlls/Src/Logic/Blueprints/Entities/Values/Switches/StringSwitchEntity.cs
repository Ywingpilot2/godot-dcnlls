using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Switches;

[GlobalClass]
[Tool]
public partial class StringSwitchEntity : BaseEntity
{
    [Export] public string[] Values = [];
    [InputProperty] public int Index = 0;
    [OutputProperty] public string Out = "";

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Index)
        {
            Index = value.As<int>();
            Out = Values[Mathf.PosMod(Index, Values.Length)];
            PushPropertyUpdate(PropertyName.Out, Out);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}