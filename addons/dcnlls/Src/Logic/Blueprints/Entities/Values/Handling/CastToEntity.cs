using System.Globalization;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class CastToEntity : BaseEntity
{
    [InputProperty] public Variant Value;
    [InputProperty] [OutputProperty] public bool BoolValue;
    [InputProperty] [OutputProperty] public int IntValue;
    [InputProperty] [OutputProperty] public float FloatValue;
    [InputProperty] [OutputProperty] public string StringValue = "";

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        base._OnPropertyUpdate(property, value);
        
        switch (property)
        {
            case nameof(BoolValue):
            {
                if (BoolValue)
                    IntValue = 1;
                else
                    IntValue = 0;

                FloatValue = IntValue;
                StringValue = BoolValue.ToString();
            } break;
            case nameof(IntValue):
            {
                BoolValue = IntValue > 0;
                FloatValue = IntValue;
                StringValue = IntValue.ToString();
            } break;
            case nameof(FloatValue):
            {
                BoolValue = FloatValue > 0;
                IntValue = (int)FloatValue;
                StringValue = FloatValue.ToString(CultureInfo.InvariantCulture);
            } break;
            case nameof(Value):
            {
                BoolValue = Value.AsBool();
                IntValue = Value.AsInt32();
                FloatValue = Value.AsSingle();
                StringValue = Value.AsString();
            } break;
        }
        
        PushPropertyUpdate(PropertyName.BoolValue);
        PushPropertyUpdate(PropertyName.IntValue);
        PushPropertyUpdate(PropertyName.FloatValue);
        PushPropertyUpdate(PropertyName.StringValue);
    }
}