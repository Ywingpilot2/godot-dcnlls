using DCNLLS.Collections;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Player.Query;

[GlobalClass]
[Tool]
public partial class PlayerQueryFilterEntity : BaseEntity
{
    [Export] public bool FilterPlayers { get; set; }
    [Export] public bool FilterHost { get; set; }
    [Export] public bool FilterBots { get; set; }
    
    [InputProperty]
    public PlayerQueryResult In
    {
        get;
        set
        {
            field = value;
            NativeList<PlayerInfo> playerInfos = new NativeList<PlayerInfo>();
            foreach (PlayerInfo player in field.Players)
            {
                if (FilterBots && player.IsBot)
                    continue;
                
                if (FilterPlayers && !player.IsBot)
                    continue;
                
                if (FilterHost && player.IsHost)
                    continue;
                
                playerInfos.Add(player);
            }
            
            Out = new PlayerQueryResult(playerInfos);
        }
    }

    [OutputProperty] public PlayerQueryResult Out
    {
        get;
        set
        {
            field = value;
            if (!IsCalledFromConnection() && ValidPushContext())
                PushPropertyUpdate(PropertyName.Out, field);
        }
    }
}