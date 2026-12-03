using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Ui;

[GlobalClass]
[Tool]
public partial class ButtonGroupInfoEntity : BaseEntity
{
    [Export] [InputProperty] [OutputProperty] public ButtonGroup? ButtonGroup;
    [OutputProperty] public BaseButton? SelectedButton;
    [InputProperty] [OutputProperty] public int SelectedIndex;

    protected override void _Process(double delta)
    {
        Update();
    }

    private void Update(bool force = false)
    {
        if (ButtonGroup == null)
        {
            if (SelectedButton != null || force)
            {
                SelectedButton = null;
                SelectedIndex = 0;
                PushPropertyUpdate(PropertyName.SelectedButton);
                PushPropertyUpdate(PropertyName.SelectedIndex);
            }
            
            return;
        }

        Array<BaseButton> buttons = ButtonGroup.GetButtons();
        if (SelectedButton != ButtonGroup.GetPressedButton() || force)
        {
            SelectedButton = ButtonGroup.GetPressedButton();
            PushPropertyUpdate(PropertyName.SelectedButton);
        }

        if (SelectedIndex != buttons.IndexOf(SelectedButton) || force)
        {
            SelectedIndex = buttons.IndexOf(SelectedButton);
            PushPropertyUpdate(PropertyName.SelectedIndex);
        }
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.SelectedIndex)
        {
            SelectedIndex = value.AsInt32();
            SelectButton(SelectedIndex);
        }
        else if (property == PropertyName.ButtonGroup)
        {
            ButtonGroup = value.As<ButtonGroup>();
            SelectButton(SelectedIndex);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private void SelectButton(int index)
    {
        if (ButtonGroup == null)
            return;
            
        Array<BaseButton> buttons = ButtonGroup.GetButtons();
        buttons[Mathf.Clamp(index, 0, buttons.Count - 1)].ButtonPressed = true;
        PushPropertyUpdate(PropertyName.SelectedIndex);
    }
}