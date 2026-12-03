using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Tweening;

[GlobalClass]
[Tool]
public partial class FloatTweenEntity : BaseEntity
{
    [Export] public bool AutoStart { get; set; }
    [Export] public bool InactiveOut { get; set; }
    [Export] public float Duration { get; set; }
    [InputProperty] public float From;
    [InputProperty] public float To;
    [OutputProperty] public float Out;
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
            if (percent < 1)
            {
                Out = Mathf.Lerp(From, To, percent);
            }
            else
            {
                Out = To;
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
            To = value.AsSingle();
            _timePassed = 0;

            if (!_active && InactiveOut)
            {
                Out = To;
                PushPropertyUpdate(PropertyName.Out);
            }
        }
        else if (property == PropertyName.From)
        {
            From = value.AsSingle();
            Out = From;
            bool started = _started;
            Reset();
            _started = started;
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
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
        Out = From;
        PushPropertyUpdate(PropertyName.Out);
    }
}