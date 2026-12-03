using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Query;

[GlobalClass]
[Tool]
public partial class SetMetaEntity : BaseEntity
{
    [Export] public StringName MetaName { get; set; }
    
    [InputProperty] public Variant Value;

#if TOOLS
    public override string GetSubHeader()
    {
        return MetaName;
    }
#endif

    [EventInput]
    public void In()
    {
        AttachedNode.SetMeta(MetaName, Value);
    }
}