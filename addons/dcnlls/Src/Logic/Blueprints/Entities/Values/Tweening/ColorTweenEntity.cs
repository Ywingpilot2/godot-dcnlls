using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Tweening;

[GlobalClass]
[Tool]
public partial class ColorTweenEntity : BaseEntity
{
    [Export] public bool AutoStart { get; set; }
    [Export] public bool InactiveOut { get; set; }
    [Export] public float Duration { get; set; }
    [InputProperty] [Export] public bool Reversed;
    [InputProperty] public Color From;
    [InputProperty] public Color To;
    [OutputProperty] public Color Out;
    private bool _started;
    private bool _active;
    private double _timePassed;

    public override Array<StringName> GetOutputEvents()
    {
        return ["Finished"];
    }

    public override void _Ready()
    {
        if (AutoStart && ValidPushContext())
            Start();
    }

    protected override void _Process(double delta)
    {
        if (_started)
        {
            float percent = Mathf.Clamp((float)(_timePassed / Duration), 0, 1);
            Color from = From;
            Color to = To;
            if (Reversed)
            {
                from = To;
                to = From;
            }
            
            if (percent < 1)
            {
                Out = from.Lerp(to, percent);
            }
            else
            {
                Out = to;
                _started = false;
                PushEvent("Finished", new EventPushInfo());
            }

            _timePassed += delta;
            PushPropertyUpdate(PropertyName.Out);
        }
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.To)
        {
            To = value.AsColor();
            if (!Reversed)
            {
                SetTo(To);
            }
            else
            {
                SetFrom(To);
            }
        }
        else if (property == PropertyName.From)
        {
            From = value.AsColor();
            if (!Reversed)
            {
                SetFrom(From);
            }
            else
            {
                SetTo(From);
            }
        }
        else if (property == PropertyName.Reversed)
        {
            bool started = _started;
            Reset();
            if (started)
                Start();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private void SetTo(Color to)
    {
        _timePassed = 0;

        if (!_active && InactiveOut)
        {
            Out = to;
            PushPropertyUpdate(PropertyName.Out);
        }
    }

    private void SetFrom(Color from)
    {
        Out = from;
        bool started = _started;
        Reset();
        _started = started;
    }

    [EventInput]
    public void Start()
    {
        _timePassed = 0;
        _started = true;
    }

    [EventInput]
    public void Stop()
    {
        Reset();
        _started = false;
        _timePassed = 0;
    }

    [EventInput]
    public void Reset()
    {
        _timePassed = 0;
        _started = false;
        if (!Reversed)
            Out = From;
        else
            Out = To;
        
        PushPropertyUpdate(PropertyName.Out);
    }
}