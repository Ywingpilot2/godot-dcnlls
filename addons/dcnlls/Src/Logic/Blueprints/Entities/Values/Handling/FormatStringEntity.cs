using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[Tool]
[GlobalClass]
public partial class FormatStringEntity : BaseEntity
{
    [Export] [InputProperty] public Variant Value;
    [Export] public string Format = "";
    [OutputProperty] public string Output;

#if TOOLS
    public override string GetSubHeader()
    {
        string header = "Format: ";
        if (string.IsNullOrEmpty(Format))
            header += "None";
        else
            header += Format;
        
        return header;
    }
#endif

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Value)
        {
            switch (value.VariantType)
            {
                case Variant.Type.Float:
                case Variant.Type.Int:
                {
                    Output = value.Obj switch
                    {
                        float f => f.ToString(Format),
                        double d => d.ToString(Format),
                        short s => s.ToString(Format),
                        int i => i.ToString(Format),
                        long l => l.ToString(Format),
                        ushort us => us.ToString(Format),
                        uint ui => ui.ToString(Format),
                        ulong ul => ul.ToString(Format),
                        _ => Output
                    };
                } break;
                case Variant.Type.Nil:
                {
                    Output = "NULL";
                } break;
                default:
                {
                    Output = value.AsString();
                } break;
            }
            
            PushPropertyUpdate(PropertyName.Output);
        }
    }
}