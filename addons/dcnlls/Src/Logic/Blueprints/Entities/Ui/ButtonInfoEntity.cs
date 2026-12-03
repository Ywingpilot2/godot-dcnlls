using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Ui;

[GlobalClass]
[Tool]
public partial class ButtonInfoEntity : BaseEntity
{
    [Export] public string ButtonPath;
    [InputProperty] [OutputProperty] public Button? Button;
    [InputProperty] [OutputProperty] public string text;
    [InputProperty] [OutputProperty] public bool disabled;
    [InputProperty] [OutputProperty] public bool button_pressed;
    [InputProperty] [OutputProperty] public ButtonGroup? button_group;

    public override Array<StringName> GetOutputEvents()
    {
        return ["ButtonPressed"];
    }

    protected override void _Process(double delta)
    {
        UpdateEntityState();
    }

    private void UpdateEntityState(bool force = false)
    {
        Button? button;
        if (Button != null)
        {
            button = Button;
        }
        else
        {
            button = AttachedNode.GetNodeOrNull<Button>(ButtonPath);
        }

        if (button != Button || force)
        {
            if (Button != null)
            {
                Button.Pressed -= ButtonOnPressed;
            }
            
            Button = button;
            Button.Pressed += ButtonOnPressed;
            PushPropertyUpdate(PropertyName.Button, button);
        }
        
        if (force)
        {
            if (button == null)
            {
                text = string.Empty;
                disabled = false;
                button_pressed = false;
                button_group = null;
            }
            else
            {
                text = button.Text;
                disabled = button.Disabled;
                button_pressed = button.ButtonPressed;
                button_group = button.ButtonGroup;
            }
            
            PushPropertyUpdates([PropertyName.text, PropertyName.disabled, PropertyName.button_pressed, PropertyName.button_group]);
            return;
        }
        
        if (button == null)
            return;
        
        if (text != button.Text)
        {
            text = button.Text;
            PushPropertyUpdate(PropertyName.text);
        }

        if (disabled != button.Disabled)
        {
            disabled = button.Disabled;
            PushPropertyUpdate(PropertyName.disabled);
        }

        if (button_pressed != button.ButtonPressed)
        {
            button_pressed = button.ButtonPressed;
            PushPropertyUpdate(PropertyName.button_pressed);
        }

        if (button_group != button.ButtonGroup)
        {
            button_group = button.ButtonGroup;
            PushPropertyUpdate(PropertyName.button_group);
        }
    }

    private void ButtonOnPressed()
    {
        PushEvent("ButtonPressed", new EventPushInfo());
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        Button? button;
        if (Button != null)
        {
            button = Button;
        }
        else
        {
            button = AttachedNode.GetNodeOrNull<Button>(ButtonPath);
        }
        
        if (button == null)
            return;
        
        button.Set(property, value);
        Set(property, value);
        PushPropertyUpdate(property, value);
    }
}