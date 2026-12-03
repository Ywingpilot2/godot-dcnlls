using System.Threading.Tasks;
using Godot;
using Godot.Collections;

namespace DCNLLS.Extensions;

public static class PopupUtils
{
    public static async Task<string?> PopupContextMenu(Array<string> options, Control control)
    {
        PopupMenu popupMenu = new PopupMenu();
        foreach (string option in options)
        {
            popupMenu.AddItem(option);
        }
        
        control.AddChild(popupMenu);
        if (!popupMenu.IsNodeReady())
            await control.ToSignal(popupMenu, Node.SignalName.Ready);

        int result = await popupMenu.Popup(DisplayServer.MouseGetPosition());
        if (result == -1)
            return null;
        
        popupMenu.QueueFree();
        return popupMenu.GetItemText(result);
    }
}