using System.Linq;
using Godot;
using Godot.Collections;

namespace DCNLLS.Developer.Commands;

public partial class PropertyCallableCommand : BaseCommand
{
    public override StringName Name { get; set; }
    public Callable GetCallable { get; set; }
    public Callable SetCallable { get; set; }
    
    public override void Trigger(Array<Variant> args)
    {
        if (args.Count == 0)
        {
            DeveloperConsole.Print(GetCallable.Call().AsString());
        }
        else
        {
            SetCallable.Call(args.ToArray());
            DeveloperConsole.Print($"{Name}: {GetCallable.Call().AsString()}");
        }
    }

    public override Variant GetReturnValue(Array<Variant> args)
    {
        return GetCallable.Call();
    }

    public override Array<string> GetArgumentTypes()
    {
        return [$"{SetCallable.Delegate.Method.GetParameters()[0].ParameterType.Name}?"];
    }

    public override Array<string> GetArgumentNames()
    {
        return ["value"];
    }

    public override int GetRequiredArgumentCount()
    {
        return 0;
    }
}