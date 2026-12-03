using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Flow;

[GlobalClass]
[Tool]
public partial class EventSwitchEntity : BaseEntity
{
    [Export]
    public int DefaultOut
    {
        get;
        set => field = Mathf.Wrap(value, 0, OutCount);
    }
    public int Out;

    [Export]
    public int OutCount
    {
        get;
        set
        {
            field = Mathf.Max(value, 1);
            EmitChanged();
        }
    } = 1;

    public override void _Ready()
    {
        Out = DefaultOut;
    }

    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> outputs = base.GetOutputEvents();
        for (int i = 0; i < OutCount; i++)
        {
            outputs.Add($"Out{i}");
        }
        
        return outputs;
    }

    [EventInput]
    public void In()
    {
        PushEvent($"Out{Out}");
    }

    [EventInput]
    public void NextOut()
    {
        Out = Mathf.Wrap(Out + 1, 0, OutCount);
    }

    [EventInput]
    public void Reset()
    {
        Out = DefaultOut;
    }
}