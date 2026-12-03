using DCNLLS.Networking.LobbyManagement;
using Godot;
using Godot.Collections;

namespace DCNLLS.Developer.Commands;

public partial class LoadLevelCommand : BaseCommand
{
    public override StringName Name { get; set; }
    public string LevelId { get; set; } = "Frontend";
    
    public override void Trigger(Array<Variant> args)
    {
        if (args.Count == 0)
        {
            Lobby.Instance.LoadGame(LevelId);
        }
        else
        {
            DeveloperConsole.Print("Too many arguments: This command does not support any arguments.");
        }
    }

    public override Variant GetReturnValue(Array<Variant> args)
    {
        return default;
    }

    public override Array<string> GetArgumentTypes()
    {
        return [];
    }

    public override Array<string> GetArgumentNames()
    {
        return [];
    }

    public override int GetRequiredArgumentCount()
    {
        return 0;
    }
}