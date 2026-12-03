using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values;

[GlobalClass]
[Tool]
public partial class BoolEntity : BaseEntity
{
    [Export] [InputProperty] [OutputProperty] public bool Value;

#if TOOLS
    public override string GetSubHeader()
    {
        return Value.ToString();
    }
#endif

    public override void _Ready()
    {
        if (ValidPushContext())
            PushPropertyUpdate(PropertyName.Value);
    }

    [EventInput]
    public void SetTrue()
    {
        Value = true;
        PushPropertyUpdate(PropertyName.Value);
    }
    
    [EventInput]
    public void SetFalse()
    {
        Value = false;
        PushPropertyUpdate(PropertyName.Value);
    }

    [EventInput]
    public void Flip()
    {
        Value = !Value;
        PushPropertyUpdate(PropertyName.Value, Value);
    }
}