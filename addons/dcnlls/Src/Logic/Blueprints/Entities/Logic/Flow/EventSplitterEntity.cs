using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Flow;

[GlobalClass]
[Tool]
public partial class EventSplitterEntity : BaseEntity
{
#if TOOLS
    public override Array<StringName> GetOutputEvents()
    {
        return ["OnImpulse"];
    }
#endif

    [EventInput]
    public void Impulse()
    {
        PushEvent("OnImpulse");
    }
}