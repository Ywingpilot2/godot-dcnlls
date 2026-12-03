using System;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query;

[GlobalClass]
[Tool]
public partial class GetDataEntity : BaseEntity
{
    [Export] public bool AutoUpdate { get; set; } = true;
    [Export] public StringName ValueName { get; set; }
    [Export] public GetDataUpdateFlags UpdateFlags { get; set; } = GetDataUpdateFlags.OnReady;

    [InputProperty] public GodotObject? In;
    [OutputProperty] public Variant Out;
    
    [Flags]
    public enum GetDataUpdateFlags
    {
        OnReady = 0b1,
        OnPhysics = 0b10,
        OnProcess = 0b100,
        OnChange = 0b1000,
        OnIn = 0b10000,
    }

    public override void _Ready()
    {
        if (UpdateFlags.HasFlag(GetDataUpdateFlags.OnReady) && ValidPushContext())
            Update();
    }

#if TOOLS
    public override string GetSubHeader()
    {
        return ValueName;
    }
#endif

    protected override void _Process(double delta)
    {
        if (UpdateFlags.HasFlag(GetDataUpdateFlags.OnProcess))
            Update();
    }

    protected override void _PhysicsProcess(double delta)
    {
        if (UpdateFlags.HasFlag(GetDataUpdateFlags.OnPhysics))
            Update();
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            GodotObject gobject = value.AsGodotObject();
            if (In != null && In is Resource oldRes)
            {
                oldRes.Changed -= OnChanged;
            }
            
            In = gobject;
            if (gobject is Resource res)
            {
                res.Changed += OnChanged;
            }

            if (UpdateFlags.HasFlag(GetDataUpdateFlags.OnIn))
            {
                Update();
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private void OnChanged()
    {
        if (UpdateFlags.HasFlag(GetDataUpdateFlags.OnChange))
            Update();
    }

    [EventInput]
    public void Update()
    {
        GodotObject? gobject = In;
        if (gobject == null)
        {
            gobject = AttachedNode;
        }
        
        Variant o = gobject.Get(ValueName);
        if (Equals(o.Obj, Out.Obj))
            return;

        Out = o;
        PushPropertyUpdate(PropertyName.Out);
    }
}