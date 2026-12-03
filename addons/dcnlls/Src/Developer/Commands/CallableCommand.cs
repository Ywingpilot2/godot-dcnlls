using System.Linq;
using System.Reflection;
using Godot;
using Godot.Collections;

namespace DCNLLS.Developer.Commands;

[GlobalClass]
public partial class CallableCommand : BaseCommand
{
    public override StringName Name { get; set; }
    public Callable Callable { get; set; }
    
    public override void Trigger(Array<Variant> args)
    {
        if (args.Count < GetArgumentTypes().Count)
        {
            if (Callable.Delegate != null)
            {
                foreach (ParameterInfo parameterInfo in Callable.Delegate.Method.GetParameters())
                {
                    if (parameterInfo.IsOptional)
                    {
                        Variant variant = parameterInfo.DefaultValue switch
                        {
                            Color color => Variant.From(color),
                            int i => Variant.From(i),
                            float f => Variant.From(f),
                            string s => Variant.From(s),
                            bool b => Variant.From(b),

                            _ => new Variant()
                        };
                        args.Add(variant);
                    }
                }
            }
            else
                args.Resize(GetArgumentTypes().Count);
        }
        
        
        Callable.CallDeferred(args.ToArray());
    }

    public override Variant GetReturnValue(Array<Variant> args)
    {
        return Callable.Call(args.ToArray());
    }

    public override Array<string> GetArgumentTypes()
    {
        Array<string> args = new Array<string>();
        if (Callable.Delegate == null)
            return args;
        
        foreach (ParameterInfo argument in Callable.Delegate.Method.GetParameters())
        {
            if (argument.IsOptional)
                args.Add(argument.ParameterType.Name + "?");
            else
                args.Add(argument.ParameterType.Name);
        }
        
        return args;
    }

    public override Array<string> GetArgumentNames()
    {
        Array<string> args = new Array<string>();
        if (Callable.Delegate == null)
            return args;
        
        foreach (ParameterInfo argument in Callable.Delegate.Method.GetParameters())
        {
            args.Add(argument.Name ?? "value");
        }
        
        return args;
    }

    public override int GetRequiredArgumentCount()
    {
        if (Callable.Delegate == null)
            return 0;

        int count = 0;
        foreach (ParameterInfo parameterInfo in Callable.Delegate.Method.GetParameters())
        {
            if (!parameterInfo.IsOptional)
                count++;
        }
        
        return count;
    }
}