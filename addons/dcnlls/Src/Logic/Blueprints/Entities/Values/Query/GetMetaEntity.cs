using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query;

[GlobalClass]
[Tool]
public partial class GetMetaEntity : BaseEntity
{
    [Export] public StringName MetaName;
    [Export] public bool InProcess { get; set; }
    [Export] public bool InPhysics { get; set; }
    
    [InputProperty] public GodotObject? Gobject;
    [OutputProperty] public Variant Value;
    
    public override void _Ready()
    {
        if (ValidPushContext())
            In();
    }

#if TOOLS
    public override string GetSubHeader()
    {
        return MetaName;
    }
#endif

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Gobject)
        {
            Gobject = value.AsGodotObject();
            In();
        }
        else if (property == PropertyName.MetaName)
        {
            MetaName = value.AsString();
            In();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    protected override void _Process(double delta)
    {
        if (InProcess)
            In();
    }

    protected override void _PhysicsProcess(double delta)
    {
        if (InPhysics)
            In();
    }

    [EventInput]
    public void In()
    {
        GodotObject? gobject = Gobject;
        
        if (gobject == null)
        {
            gobject = AttachedNode;
        }
        
        Variant value = gobject.GetMeta(MetaName);
        PushIfChanged(PropertyName.Value, value);
    }
}