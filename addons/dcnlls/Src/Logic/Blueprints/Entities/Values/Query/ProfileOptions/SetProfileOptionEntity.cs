using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.ProfileOptions;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query.ProfileOptions;

[GlobalClass]
[Tool]
public partial class SetProfileOptionEntity : BaseEntity
{
    [Export] public string Name { get; set; } = "";
    [InputProperty] public Variant Value;

#if TOOLS
    public override string GetSubHeader()
    {
        return Name;
    }
#endif

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Value)
        {
            Value = value;
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    [EventInput]
    public void Apply()
    {
        ProfileOptionsManager.SetVar(Name, Value);
        ProfileOptionsManager.Instance.Database.ApplySettings();
    }

    [EventInput]
    public void Save()
    {
        ProfileOptionsManager.SetVar(Name, Value);
        ProfileOptionsManager.Instance.SaveProfileOptions();
    }
}