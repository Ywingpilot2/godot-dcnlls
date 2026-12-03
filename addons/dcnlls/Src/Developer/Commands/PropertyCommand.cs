using Godot;
using Godot.Collections;

namespace DCNLLS.Developer.Commands;

public partial class PropertyCommand : BaseCommand
{
    public override StringName Name { get; set; }
    public StringName PropName { get; set; } = null!;
    public GodotObject Gobject { get; set; } = null!;
    
    public override void Trigger(Array<Variant> args)
    {
        if (args.Count == 1)
        {
            Gobject.Set(PropName, args[0]);
            DeveloperConsole.Print($"{PropName}: {Gobject.Get(PropName).AsString()}");
        }
        else if (args.Count != 0)
            DeveloperConsole.Print("Too many arguments: This command only supports one or no arguments.");
        else
            DeveloperConsole.Print(Gobject.Get(PropName).AsString());
    }

    public override Variant GetReturnValue(Array<Variant> args)
    {
        return Gobject.Get(PropName);
    }

    public override Array<string> GetArgumentTypes()
    {
        return [$"{GetReturnValue(new Array<Variant>()).VariantType}?"];
    }

    public override Array<string> GetArgumentNames()
    {
        return ["value"];
    }

    public override int GetRequiredArgumentCount()
    {
        return 0;
    }

    public override void Cleanup()
    {
        base.Cleanup();
        Gobject = null; // remove our reference to Gobject(incase its a RefCounted)
    }
}