using DCNLLS.Collections;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class DelayEntity : BaseEntity
{
    [Export] [InputProperty] public double Delay = 0.25;
    [Export] public bool AutoStart { get; set; }
    [Export] public bool AllowMultiple { get; set; }
    [Export] public bool RunOnce { get; set; }
    [Export] public Timer.TimerProcessCallback ProcessCallback { get; set; }
    
    private bool _lock;
    private readonly NativeList<(EventPushInfo, double)> _delayPushes = new NativeList<(EventPushInfo, double)>();

    public override void _Ready()
    {
        if (AutoStart)
            In(new EventPushInfo(new EventStack("DelayEntity.Ready", "DelayEntity.In"), 0));
    }

#if TOOLS
    public override string GetSubHeader()
    {
        string header = $"Delay: {Delay}";
        if (AutoStart)
            header += $"\nAutoStart: {AutoStart}";
        
        if (RunOnce)
            header += $"\nRunOnce: {RunOnce}";
        
        return header;
    }
#endif

    protected override void _Process(double delta)
    {
        if (ProcessCallback == Timer.TimerProcessCallback.Idle)
        {
            _ProcessDelay(delta);
        }
    }

    protected override void _PhysicsProcess(double delta)
    {
        if (ProcessCallback == Timer.TimerProcessCallback.Physics)
        {
            _ProcessDelay(delta);
        }
    }

    private void _ProcessDelay(double delta)
    {
        for (int i = 0; i < _delayPushes.Count; i++)
        {
            (EventPushInfo, double) delayPush = _delayPushes[i];
            delayPush.Item2 += delta;
            if (delayPush.Item2 >= Delay)
            {
                _delayPushes.RemoveAt(i);
                i--;
                PushEvent("Out", delayPush.Item1);
            }
            else
            {
                _delayPushes[i] = delayPush;
            }
        }
    }

    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> events = base.GetOutputEvents();
        events.Add("Out");
        
        return events;
    }

    [EventInput]
    public void In(EventPushInfo info)
    {
        if (_lock)
            return;
        
        if (!AllowMultiple && _delayPushes.Count != 0)
            return;
        
        _delayPushes.Add((info, 0));
        if (RunOnce)
            _lock = true;
    }

    [EventInput]
    public void Stop()
    {
        _delayPushes.Clear();
        for (int i = 0; i < _delayPushes.Count; i++)
        {
            (EventPushInfo, double) delayPush = _delayPushes[i];
            delayPush.Item2 = 0;
            _delayPushes[i] = delayPush;
        }
    }

    [EventInput]
    public void Reset()
    {
        _delayPushes.Clear();
        _lock = false;
        for (int i = 0; i < _delayPushes.Count; i++)
        {
            (EventPushInfo, double) delayPush = _delayPushes[i];
            delayPush.Item2 = 0;
            _delayPushes[i] = delayPush;
        }
    }

    [EventInput]
    public void Restart(EventPushInfo info)
    {
        if (_delayPushes.Count == 0)
        {
            In(info);
        }
        else
        {
            for (int i = 0; i < _delayPushes.Count; i++)
            {
                (EventPushInfo, double) delayPush = _delayPushes[i];
                delayPush.Item2 = 0;
                _delayPushes[i] = delayPush;
            }
        }
    }
}