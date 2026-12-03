using DCNLLS.Developer;
using Godot;

namespace DCNLLS.Logic.Monitors;

[GlobalClass]
public partial class ConsoleMessageListener : Node
{
    [Signal]
    public delegate void OnConsolePrintedEventHandler(string message);

    public override void _Ready()
    {
        DeveloperConsole.Instance.OnCommandLineMessage += InstanceOnOnCommandLineMessage;
    }

    private void InstanceOnOnCommandLineMessage(string message)
    {
        EmitSignal(SignalName.OnConsolePrinted, message);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
            DeveloperConsole.Instance.OnCommandLineMessage -= InstanceOnOnCommandLineMessage;
    }
}