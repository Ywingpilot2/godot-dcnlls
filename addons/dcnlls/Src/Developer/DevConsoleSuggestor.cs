using System;
using DCNLLS.Developer.Commands;
using Godot;
using Godot.Collections;

namespace DCNLLS.Developer;

public partial class DevConsoleSuggestor : PanelContainer
{
    [Export] public LineEdit LineEdit;
    [Export] public RichTextLabel Label;
    private BaseCommand? _selectedCommand;
    
    public override void _Process(double delta)
    {
        if (!GetParent<CanvasItem>().Visible || string.IsNullOrEmpty(LineEdit.Text))
        {
            Label.Text = "";
            Hide();
            return;
        }

        BaseCommand? selectedCommand = null;
        int bestIdx = -1;
        foreach (BaseCommand command in DeveloperConsole.Instance.GetCommands())
        {
            if (!(command.ToString().Contains(LineEdit.Text, StringComparison.OrdinalIgnoreCase)))
                continue;

            if (bestIdx == -1 ||
                command.ToString().IndexOf(LineEdit.Text, StringComparison.OrdinalIgnoreCase) < bestIdx ||
                command.ToString().Length < selectedCommand!.Name.ToString().Length)
            {
                selectedCommand = command;
                bestIdx = command.ToString().IndexOf(LineEdit.Text, StringComparison.OrdinalIgnoreCase);
            }
        }

        if (selectedCommand == null)
        {
            Label.Text = "";
            Hide();
            return;
        }

        _selectedCommand = selectedCommand;
        Array<string> inputNames = selectedCommand.GetArgumentNames();
        Array<string> inputTypes = selectedCommand.GetArgumentTypes();
        
        string name = selectedCommand.Name + "(";
        
        for (int i = 0; i < inputNames.Count; i++)
        {
            string inputName = inputNames[i];
            string inputType = inputTypes[i];
            name += $"[color=sky_blue]{inputType}[/color] [color=light_slate_gray]{inputName}[/color], ";
        }

        name = name.TrimEnd(',', ' ');
        name += ")";
        
        Label.Text = name;
        Show();
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!Visible || _selectedCommand == null)
            return;

        if (inputEvent is InputEventKey eventKey)
        {
            if (eventKey.Keycode is Key.Up or Key.Tab && eventKey.IsReleased())
            {
                LineEdit.Text = _selectedCommand.Name + " ";
                LineEdit.CaretColumn = LineEdit.Text.Length;
                LineEdit.CallDeferred(Control.MethodName.GrabFocus);
                GetViewport().SetInputAsHandled();
            }
        }
    }
}