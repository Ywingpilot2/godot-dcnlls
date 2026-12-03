using DCNLLS.Collections;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Player.Query;

[Tool]
public partial class PlayerQueryResult : RefCounted
{
    public PlayerQueryResult()
    {
        
    }

    public PlayerQueryResult(NativeList<PlayerInfo> players) : base()
    {
        Players = players;
    }
    
    public readonly NativeList<PlayerInfo> Players = new NativeList<PlayerInfo>();
}