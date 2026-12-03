using System.Diagnostics;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Ui;

[GlobalClass]
[Tool]
public partial class SetControlCenterPosition : BaseEntity
{
    [InputProperty] public Node InControl;
    [InputProperty] public Vector2 GlobalPosition;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.InControl)
        {
            InControl = value.As<Node>();
            Debug.Assert(InControl is null or Control, "InControl is null or Control", "The provided InControl must be a node of type Control");
            
            Control control = value.As<Control>();
            control.GlobalPosition = GlobalPosition;
        }
        else if (property == PropertyName.GlobalPosition)
        {
            GlobalPosition = value.As<Vector2>();
            Debug.Assert(InControl is Control, "InControl is null or Control", "The provided InControl must be a node of type Control");
            if (InControl is Control control)
                control.GlobalPosition = GlobalPosition - (control.Size / 2);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}