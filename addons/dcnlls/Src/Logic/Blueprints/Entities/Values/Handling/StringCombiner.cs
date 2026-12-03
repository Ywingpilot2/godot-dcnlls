using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Handling;

[GlobalClass]
[Tool]
public partial class StringCombiner : BaseEntity
{
    private int _inputCount;

    [Export]
    public int InputCount
    {
        get => _inputCount;
        set
        {
            _inputCount = value;
            _inputs.Resize(value);
            EmitSignalChanged();
        }
    }

    [OutputProperty] public string Output = "";
    [Export(PropertyHint.MultilineText)] public string Text = "";
    private Array _inputs = new Array();

#if TOOLS
    public override string GetSubHeader()
    {
        return Text;
    }
#endif

    public override Array<StringName> GetPropertyInputs()
    {
        Array<StringName> inputs = base.GetPropertyInputs();
        for (int i = 0; i < InputCount; i++)
        {
            inputs.Add($"Input{i + 1}");
        }
        
        return inputs;
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property.ToString().StartsWith("Input"))
        {
            int index = int.Parse(property.ToString().Replace("Input", "")) - 1;
            _inputs[index] = value;
            string text = Text;
            for (int i = 0; i < _inputs.Count; i++)
            {
                text = text.Replace($"{{{i}}}", _inputs[i].AsString());
            }
            
            Output = text;
            PushPropertyUpdate(PropertyName.Output);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}