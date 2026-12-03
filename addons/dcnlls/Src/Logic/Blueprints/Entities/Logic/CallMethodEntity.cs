using System.Linq;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class CallMethodEntity : BaseEntity
{
    [Export] public bool AllowSelf { get; set; }
    [Export] public StringName InMethodName { get; set; }

    [Export]
    public int ArgCount
    {
        get => _argCount;
        set
        {
            _argCount = value;
            EmitChanged();
        }
    }

    [InputProperty] public GodotObject? In;
    [OutputProperty] public Variant Out;
    private Array<Variant> _args;
    private int _argCount;

    public override void _Ready()
    {
        _args = new Array<Variant>();
        _args.Resize(ArgCount);
    }

#if TOOLS
    public override string GetSubHeader()
    {
        if (!string.IsNullOrEmpty(InMethodName))
            return "MethodName: " + InMethodName;
        
        return base.GetSubHeader();
    }
#endif

    public override Array<StringName> GetPropertyInputs()
    {
        Array<StringName> inputs = base.GetPropertyInputs();
        for (int i = 0; i < ArgCount; i++)
        {
            inputs.Add("arg-" + i);
        }
        
        return inputs;
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property.ToString().StartsWith("arg"))
        {
            _args[int.Parse(property.ToString().Substring("arg-".Length))] = value;
        }
        
        base._OnPropertyUpdate(property, value);
    }

    [EventInput]
    public void Call()
    {
        if (In == null && !AllowSelf)
            return;

        GodotObject gobject = In ?? AttachedNode;
        
        Out = gobject.Call(InMethodName, _args.ToArray());
        PushPropertyUpdate(PropertyName.Out);
    }
}