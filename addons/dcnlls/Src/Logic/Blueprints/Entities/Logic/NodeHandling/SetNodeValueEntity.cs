using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities.Values.Query;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.NodeHandling;

[GlobalClass]
[Tool]
public partial class SetNodeValueEntity : GetNodeEntity
{
    [Export] public bool SetMeta { get; set; }
    [Export] public StringName NodeProperty { get; set; } = "";
    [InputProperty] public Variant Value;

    public override void _Ready()
    {
        base._Ready();
        if (ValidPushContext())
            Update();
    }

    private void Update()
    {
        if (Node == null)
            return;
        
        if (SetMeta)
            Node.SetMeta(NodeProperty, Value);
        else
            Node.Set(NodeProperty, Value);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == GetNodeEntity.PropertyName.NodePath)
        {
            base._OnPropertyUpdate(property, value);
            Update();
        }
        else if (property == PropertyName.Value)
        {
            Value = value;
            Update();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}