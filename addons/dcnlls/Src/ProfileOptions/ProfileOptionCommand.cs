using DCNLLS.Developer;
using DCNLLS.Developer.Commands;
using Godot;
using Godot.Collections;

namespace DCNLLS.ProfileOptions;

public partial class ProfileOptionCommand : BaseCommand
{
    public override StringName Name { get; set; }
    public StringName OptionName { get; set; }
    public BaseProfileOptions Options { get; set; }
    
    public override void Trigger(Array<Variant> args)
    {
        if (args.Count == 0)
        {
            DeveloperConsole.PrintInfo(Options.Get(OptionName).ToString());
        }
        else
        {
            ProfileOptionsManager.Instance.SetProfileOption(Options.GetType().Name, OptionName, args[0]);
        }
    }

    public override Variant GetReturnValue(Array<Variant> args)
    {
        return Options.Get(OptionName);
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
        Options = null;
    }
}