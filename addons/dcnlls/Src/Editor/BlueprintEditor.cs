#if TOOLS
using System.Linq;
using Godot;
using System.Threading.Tasks;
using DCNLLS.Extensions;
using DCNLLS.Logic.Blueprints;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities;
using Godot.Collections;

namespace DCNLLS.Editor;

[Tool]
public partial class BlueprintEditor : Control
{
    [Export] public BlueprintGraphEditor Template;
    [Export] public Control GraphContainer;
    [Export] public Control FileButtonContainer;
    public bool IsInEditor;
    public BlueprintGraphEditor? ActiveEditor;
    public ButtonGroup ButtonGroup = new ButtonGroup
    {
        AllowUnpress = false
    };

    public override void _Ready()
    {
        if (IsInEditor)
        {
            GraphContainer.RemoveChild(Template);
        }
    }

    private EditorFileDialog? _dialog;
    public async void OpenFile()
    {
        _dialog = new EditorFileDialog();
        _dialog.FileMode = EditorFileDialog.FileModeEnum.OpenFile;
        AddChild(_dialog);
        
        _dialog.PopupFileDialog();
        Task<string> task = await Task.WhenAny(FileSelected(), DialogCancelled());
        if (string.IsNullOrEmpty(task.Result))
            return;

        string nodeName = GD.Hash(task.Result).ToString(); // Hacky work around to avoid invalid characters
        if (FileButtonContainer.GetNodeOrNull(nodeName) != null)
            return;

        Blueprint blueprint = ResourceLoader.Load<Blueprint>(task.Result);
        BlueprintGraphEditor graphEditor = (BlueprintGraphEditor)Template.Duplicate();
        graphEditor.Name = nodeName;
        graphEditor.EditedBlueprint = blueprint;
        graphEditor.IsEditor = true;
        graphEditor.Hide();
        GraphContainer.AddChild(graphEditor);
        _dialog.QueueFree();
        _dialog = null;
        
        Button button = new Button();
        if (string.IsNullOrEmpty(blueprint.ResourceName))
        {
            button.Text = blueprint.ResourcePath.Split('/').Last();
        }
        else
        {
            button.Text = blueprint.ResourceName;
        }

        button.Name = nodeName;
        button.ToggleMode = true;
        button.ButtonGroup = ButtonGroup;
        button.Alignment = HorizontalAlignment.Left;
        button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimChar;
        
        button.Connect(BaseButton.SignalName.Toggled, Callable.From<bool, Button>(FileButtonPressed), (uint)ConnectFlags.AppendSourceObject);
        button.Connect(Control.SignalName.GuiInput, Callable.From<InputEvent, Button>(ButtonGuiInput), (uint)ConnectFlags.AppendSourceObject);
        FileButtonContainer.AddChild(button);
        button.ButtonPressed = true;
    }

    private void FileButtonPressed(bool pressed, Button button)
    {
        BlueprintGraphEditor? graphEditor = GraphContainer.GetNode<BlueprintGraphEditor>(new NodePath(button.Name));
        if (graphEditor == null)
        {
            GD.PrintErr($"Cannot find graph named {button.Name} associated with button");
            return;
        }
        
        if (pressed)
        {
            ActiveEditor?.Hide();
            ActiveEditor = graphEditor;
            graphEditor.Show();
        }
        else
        {
            graphEditor.Hide();
        }
    }

    private async void ButtonGuiInput(InputEvent inputEvent, Button button)
    {
        if (inputEvent is InputEventMouseButton mouseButton && mouseButton.IsReleased() &&
            mouseButton.ButtonIndex == MouseButton.Right)
        {
            button.AcceptEvent();
            Array<string> contextMenuItems = ["Close"];
            string? result = await PopupUtils.PopupContextMenu(contextMenuItems, this);
            if (result == null)
                return;

            Button? nextButton = null;
            foreach (Node child in FileButtonContainer.GetChildren())
            {
                if (child is not Button otherButton)
                    continue;
                
                if (otherButton != button)
                    nextButton = otherButton;
                else if (nextButton != null)
                    break;
            }

            if (nextButton != null)
            {
                nextButton.ButtonPressed = true;
            }
            
            button.QueueFree();
            BlueprintGraphEditor? graphEditor = GraphContainer.GetNode<BlueprintGraphEditor>(new NodePath(button.Name));
            if (graphEditor == null)
            {
                GD.PrintErr($"Cannot find graph named {button.Name} associated with button");
                return;
            }
            
            if (ActiveEditor == graphEditor)
                ActiveEditor = null;
            graphEditor.QueueFree();
        }
    }

    public void SaveFile()
    {
        if (ActiveEditor != null)
        {
            ActiveEditor.AboutToSave();
            ResourceSaver.Save(ActiveEditor.EditedBlueprint);
            ResourceSaver.Save(ActiveEditor.EditedBlueprint.InterfaceEntity);
            foreach (BaseEntity entity in ActiveEditor.EditedBlueprint.Objects)
            {
                ResourceSaver.Save(entity);
            }

            foreach (PropertyConnection connection in ActiveEditor.EditedBlueprint.PropertyConnections)
            {
                ResourceSaver.Save(connection);
            }

            foreach (EventConnection connection in ActiveEditor.EditedBlueprint.EventConnections)
            {
                ResourceSaver.Save(connection);
            }
        }
    }

    public async Task<string> FileSelected()
    {
        SignalAwaiter awaiter = ToSignal(_dialog, FileDialog.SignalName.FileSelected);
        await awaiter;

        return awaiter.GetResult()[0].AsString();
    }

    public async Task<string> DialogCancelled()
    {
        await ToSignal(_dialog, AcceptDialog.SignalName.Canceled);
        return "";
    }
}

#endif