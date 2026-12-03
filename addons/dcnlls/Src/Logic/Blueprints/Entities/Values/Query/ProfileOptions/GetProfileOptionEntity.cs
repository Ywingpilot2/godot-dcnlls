using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.ProfileOptions;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query.ProfileOptions;

[GlobalClass]
[Tool]
public partial class GetProfileOptionEntity : BaseEntity
{
    [Export] public string Name { get; set; } = "";
    [Export] public bool OneShot;

    [OutputProperty] public bool BoolValue;
    [OutputProperty] public int IntValue;
    [OutputProperty] public float FloatValue;
    [OutputProperty] public string StringValue = "";

    public override void _Ready()
    {
        if (ValidPushContext())
        {
            ProfileOptionsManager.Instance.Database.ProfileOptionsApplied += Update;
            Update();
        }
    }

#if TOOLS
    public override string GetSubHeader()
    {
        return Name;
    }
#endif

    private bool _shot;
    private void Update()
    {
        if (_shot && OneShot)
            return;
        
        _shot = true;
        
        Variant value = ProfileOptionsManager.GetVar(Name);
        BoolValue = value.AsBool();
        IntValue = value.AsInt32();
        FloatValue = value.AsSingle();
        StringValue = value.AsString();
        
        PushPropertyUpdate(PropertyName.BoolValue);
        PushPropertyUpdate(PropertyName.IntValue);
        PushPropertyUpdate(PropertyName.FloatValue);
        PushPropertyUpdate(PropertyName.StringValue);
    }
}