using System.Globalization;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values;

[GlobalClass]
[Tool]
public partial class FloatEntity : BaseEntity
{
    [Export] [InputProperty] [OutputProperty] public float Value;
    [Export] public float IncDecValue = 1;
    
#if TOOLS
    public override string GetSubHeader()
    {
        return Value.ToString(CultureInfo.CurrentCulture);
    }
#endif
    
    public override void _Ready()
    {
        if (ValidPushContext())
            PushPropertyUpdate(PropertyName.Value);
    }

    [EventInput]
    public void Increment()
    {
        Value += IncDecValue;
        PushPropertyUpdate(PropertyName.Value);
    }
    
    [EventInput]
    public void Decrement()
    {
        Value -= IncDecValue;
        PushPropertyUpdate(PropertyName.Value);
    }
}