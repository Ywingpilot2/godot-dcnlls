using System.Linq;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Flow;

[GlobalClass]
[Tool]
public partial class EventAndGateEntity : BaseEntity
{
    private bool[] _triggers = [];
    
    [Export]
    public int Count
    {
        get;
        set
        {
            field = value;
            _triggers = new bool[Count];
            EmitChanged();
        }
    } = 1;

    public override Array<StringName> GetInputEvents()
    {
        Array<StringName> inputs = base.GetInputEvents();
        for (int i = 0; i < Count; i++)
        {
            inputs.Add($"In{i + 1}");
        }
        
        return inputs;
    }

    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> outputs = base.GetOutputEvents();
        outputs.Add("Out");
        
        return outputs;
    }

    public override void _OnEventPushed(string eventName, EventPushInfo pushInfo)
    {
        if (eventName.ToString().StartsWith("In"))
        {
#if TOOLS
            if (_triggers.Length != Count)
            {
                bool[] newTriggers = new bool[Count];
                _triggers.CopyTo(newTriggers, 0);
                _triggers = newTriggers;
            }
#endif
            
            int trigger = int.Parse(eventName.ToString().Replace("In", "")) - 1;
            if (trigger >= Count)
                return;
            
            _triggers[trigger] = true;
            if (_triggers.All(x => x))
            {
                _triggers = new bool[Count];
                PushEvent("Out");
            }
        }
        else
        {
            base._OnEventPushed(eventName, pushInfo);
        }
    }
}