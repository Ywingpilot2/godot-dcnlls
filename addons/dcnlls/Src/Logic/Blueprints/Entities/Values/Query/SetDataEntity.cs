using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query;

[GlobalClass]
[Tool]
public partial class SetDataEntity : BaseEntity
{
    [InputProperty] public GodotObject? Data;
    [Export] public bool AllowSelf = true;
    [Export] public StringName DataPropertyName { get; set; } = "";
    [InputProperty] [Export] public Variant Value;

    public override void _Ready()
    {
        if (Data != null)
            Apply();
    }

#if TOOLS
    public override string GetSubHeader()
    {
        return DataPropertyName;
    }
#endif

    [EventInput]
    public void Apply()
    {
        GodotObject? gobject = Data;
        if (gobject == null && AllowSelf)
            gobject = AttachedNode;

        if (OS.GetThreadCallerId() == OS.GetMainThreadId())
            gobject?.Set(DataPropertyName, Value);
        else
            gobject?.SetDeferred(DataPropertyName, Value);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Value)
        {
            Value = value;
            Apply();
        }
        else if (property == PropertyName.Data)
        {
            Data = value.AsGodotObject();
            Apply();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}