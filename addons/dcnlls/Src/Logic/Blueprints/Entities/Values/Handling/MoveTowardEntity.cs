using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class MoveTowardEntity : BaseEntity
{
    [Export] public float MoveRate { get; set; } = 1.0f;
    [InputProperty] public float In = float.NaN;
    [OutputProperty] public float Out = float.NaN;

    protected override void _Process(double delta)
    {
        if (float.IsNaN(In) || float.IsNaN(Out))
            return;
        
        float o = Mathf.MoveToward(Out, In, (float)(MoveRate * delta));;
        if (Mathf.IsEqualApprox(o, Out))
            o = Out;
        
        if (o != Out)
        {
            Out = o;
            PushPropertyUpdate(PropertyName.Out);
        }
    }


    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            if (float.IsNaN(In) || float.IsNaN(Out))
            {
                In = value.AsSingle();
                Out = In;
                PushPropertyUpdate(PropertyName.Out);
            }
            else
            {
                In = value.AsSingle();
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}