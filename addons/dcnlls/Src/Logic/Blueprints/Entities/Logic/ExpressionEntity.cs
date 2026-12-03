using System.Linq;
using DCNLLS.Developer;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class ExpressionEntity : BaseEntity
{
    [Export(PropertyHint.MultilineText)]
    public string Expression
    {
        get => _expression;
        set
        {
            _expression = value;
            CompileExpression();
        }
    }

#if TOOLS
    private string _compileError = "";
    [Export]
    public string CompileError
    {
        get
        {
            return _compileError;
        }
        set
        {
        }
    }
#endif

    [Export]
    public Array<string> Inputs
    {
        get => _inputs;
        set
        {
            bool duplicates = value.Count(i => value.Count(b => b.Equals(i)) != 1) > 1;
            _inputs = value;
            if (!duplicates && value.All(i => !string.IsNullOrEmpty(i)))
            {
                EmitSignalChanged();
            }
            
            CompileExpression();
        }
    }

    [Export] [OutputProperty] public Variant Output;
    private Expression _compiledExpression = new Expression();
    private string _expression = "";
    private Array _inputValues = new Array();
    private Array<string> _inputs = [];

#if TOOLS
    public override string GetSubHeader()
    {
        return Expression;
    }
#endif

    private void CompileExpression()
    {
        Error error = _compiledExpression.Parse(Expression, Inputs.ToArray());
        if (error != Error.Ok)
        {
            if (!Engine.IsEditorHint())
            {
                DeveloperConsole.PrintError($"ExpressionEntity: {_compiledExpression.GetErrorText()}");
            }
#if TOOLS
            else
            {
                _compileError = _compiledExpression.GetErrorText();
            }
#endif
        }
#if TOOLS
        else
        {
            _compileError = string.Empty;
        }
#endif
    }

    public override Array<StringName> GetPropertyInputs()
    {
        Array<StringName> inputs = new Array<StringName>();
        foreach (string input in Inputs)
        {
            inputs.Add(input);
        }
        
        return inputs;
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (Inputs.Contains(property))
        {
            _inputValues.Resize(_inputs.Count);
            _inputValues[Inputs.IndexOf(property)] = value;
            Output = _compiledExpression.Execute(_inputValues, showError:false, baseInstance:AttachedNode);
            if (_compiledExpression.HasExecuteFailed())
                DeveloperConsole.PrintError($"ExpressionEntity: {_compiledExpression.GetErrorText()}");
            else
                PushPropertyUpdate(PropertyName.Output);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}