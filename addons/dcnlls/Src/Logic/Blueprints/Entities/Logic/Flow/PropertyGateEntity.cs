using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Flow;

[GlobalClass]
[Tool]
public partial class PropertyGateEntity : BaseEntity
{
    [Export] public bool Open { get; set; }
    [InputProperty] public Variant In;
    [OutputProperty] public Variant Out;
    
    [EventInput]
    public void OpenGate()
    {
        Open = true;
        PushOut();
    }

    [EventInput]
    public void CloseGate()
    {
        Open = false;
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            In = value;
            if (Open)
            {
                PushOut();
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private void PushOut()
    {
        Out = In;
        PushPropertyUpdate(PropertyName.Out, In);
    }
}