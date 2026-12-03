using System;
using DCNLLS.UX;
using Godot;
using Godot.Collections;

namespace DCNLLS.Developer;

internal partial class DevConsoleControl : Panel
{
    [Export] public RichTextLabel DeveloperConsoleLabel { get; set; }
    [Export] public LineEdit TextBox { get; set; }
    private readonly Array<string> _history = new Array<string>();

    public override void _Ready()
    {
        DeveloperConsole.RegisterCommand("Clear", Callable.From(ClearHistory), this);
        TextBox.TextSubmitted += TextBoxOnTextSubmitted;
        Hide();
    }

    private void TextBoxOnTextSubmitted(string message)
    {
        _history.Insert(0, message);
        DeveloperConsole.Instance.EnterCommand(message.Trim());
        ResetHistoryIndex();
        TextBox.Clear();
        TextBox.CallDeferred(Control.MethodName.GrabFocus);
    }

    private int _currentHistoryIndex = -1;
    public override void _Input(InputEvent inputEvent)
    {
        if (inputEvent is InputEventKey keyEvent && keyEvent.IsReleased())
        {
            switch (keyEvent.Keycode)
            {
                case Key.Asciitilde:
                case Key.Quoteleft:
                {
                    if (!Visible && GetViewport().GuiGetFocusOwner() is not LineEdit or TextEdit)
                    {
                        Show();
                        CursorManager.RequestFreeMouse(this);
                        TextBox.CallDeferred(Control.MethodName.GrabFocus);
                        GetViewport().SetInputAsHandled();
                    }
                    else
                    {
                        Hide();
                        CursorManager.StopFreeRequest(this);
                        TextBox.Text = "";
                        GetViewport().SetInputAsHandled();
                    }
                } break;
                
                case Key.Up:
                case Key.Down:
                {
                    switch (keyEvent.Keycode)
                    {
                        case Key.Up:
                            _currentHistoryIndex++;
                            break;
                        case Key.Down:
                            _currentHistoryIndex--;
                            break;
                        default:
                            ResetHistoryIndex();
                            return;
                    }

                    _currentHistoryIndex = Math.Clamp(_currentHistoryIndex, -1, _history.Count - 1);
                    if (_currentHistoryIndex < 0)
                    {
                        TextBox.Text = "";
                    }
                    else
                    {
                        TextBox.Text = _history[_currentHistoryIndex];
                        TextBox.CaretColumn = TextBox.Text.Length;
                    }
                    
                    TextBox.CallDeferred(Control.MethodName.GrabFocus);
                    GetViewport().SetInputAsHandled();
                } break;
            }
        }
    }

    public void ResetHistoryIndex()
    {
        _currentHistoryIndex = -1;
    }

    public void ClearHistory()
    {
        _history.Clear();
        TextBox.Text = "";
        DeveloperConsoleLabel.Text = "";
        ResetHistoryIndex();
    }
}