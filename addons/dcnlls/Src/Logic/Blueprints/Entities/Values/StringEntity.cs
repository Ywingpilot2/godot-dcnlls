using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values;

[GlobalClass]
[Tool]
public partial class StringEntity : BaseEntity
{
    [Export] [OutputProperty] [InputProperty]
    public string Value = "";

#if TOOLS
    public override string GetSubHeader()
    {
        return Value;
    }
#endif
    
    public override void _Ready()
    {
        if (ValidPushContext())
            PushPropertyUpdate(PropertyName.Value);
    }
}