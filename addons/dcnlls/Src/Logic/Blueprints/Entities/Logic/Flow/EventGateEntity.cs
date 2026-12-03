using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Flow;

[GlobalClass]
[Tool]
public partial class EventGateEntity : BaseEntity
{
    [Export] public bool Open { get; set; }
    [Export] public bool QueueEvent { get; set; }
    
    private bool _awaitingQueue;
    
    public override Array<StringName> GetOutputEvents()
    {
        return new Array<StringName>()
        {
            "Out"
        };
    }

    [EventInput]
    public void In()
    {
        if (QueueEvent && !Open)
        {
            _awaitingQueue = true;
            return;
        }
        
        PushEvent("Out");
    }

    [EventInput]
    public void OpenGate()
    {
        Open = true;
        if (_awaitingQueue)
        {
            PushEvent("Out");
            _awaitingQueue = false;
        }
    }

    [EventInput]
    public void CloseGate()
    {
        Open = false;
    }
}