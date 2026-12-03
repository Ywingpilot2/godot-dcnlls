using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking.LobbyManagement;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Flow;

[GlobalClass]
[Tool]
public partial class LocalPlayerEventGate : BaseEntity
{
    [Export] public bool Not { get; set; }

    [InputProperty] public uint PlayerId;

#if TOOLS
    public override Array<StringName> GetOutputEvents()
    {
        return ["Out"];
    }
#endif

    [EventInput]
    public void In()
    {
        bool isPlayer = PlayerId == Lobby.LocalPlayerInfo.PlayerId;
        if (Not)
            isPlayer = !isPlayer;
        
        if (!isPlayer)
            return;
        
        PushEvent("Out");
    }
}