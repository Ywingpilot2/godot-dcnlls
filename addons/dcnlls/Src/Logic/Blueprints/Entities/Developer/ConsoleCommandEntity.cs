using DCNLLS.Developer;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Developer;

[GlobalClass]
[Tool]
public partial class ConsoleCommandEntity : BaseEntity
{
    [Export] public StringName CommandName { get; set; } = "Command";

    public override void _Ready()
    {
        DeveloperConsole.UnregisterCommand(CommandName);
        DeveloperConsole.RegisterCommand(CommandName, Callable.From(() =>
        {
            PushEvent("OnCommand", new EventPushInfo());
        }));
    }

    public override Array<StringName> GetOutputEvents()
    {
        return new Array<StringName>()
        {
            "OnCommand"
        };
    }

#if TOOLS
    public override string GetSubHeader()
    {
        return CommandName;
    }
#endif
}