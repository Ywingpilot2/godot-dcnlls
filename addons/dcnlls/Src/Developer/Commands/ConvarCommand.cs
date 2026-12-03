using Godot;
using Godot.Collections;

namespace DCNLLS.Developer.Commands;

public partial class ConvarCommand : BaseCommand
{
    public override StringName Name { get; set; }
    public override void Trigger(Array<Variant> args)
    {
        if (args.Count == 1)
        {
            DeveloperConsole.SetConvar(Name, args[0]);
            DeveloperConsole.Print($"{Name}: {DeveloperConsole.GetConvar(Name)}");
        }
        else if (args.Count != 0)
            DeveloperConsole.Print("Too many arguments: This command only supports one or no arguments.");
        else
            DeveloperConsole.Print(DeveloperConsole.ReadConvar(Name).AsString());
    }

    public override Variant GetReturnValue(Array<Variant> args)
    {
        return DeveloperConsole.GetConvar(Name);
    }

    public override Array<string> GetArgumentTypes()
    {
        if (DeveloperConsole.ReadConvar(Name).VariantType != Variant.Type.Nil)
        {
            return [DeveloperConsole.ReadConvar(Name).VariantType + "?"];
        }
        
        return ["String?"];
    }

    public override Array<string> GetArgumentNames()
    {
        return ["Value"];
    }

    public override int GetRequiredArgumentCount()
    {
        return 0;
    }
}