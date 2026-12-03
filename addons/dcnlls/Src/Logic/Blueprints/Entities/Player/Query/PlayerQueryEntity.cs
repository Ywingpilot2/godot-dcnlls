using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Player.Query;

[GlobalClass]
[Tool]
public partial class PlayerQueryEntity : BaseEntity
{
    [OutputProperty] public PlayerQueryResult Result = new PlayerQueryResult();
    
    public override void _Ready()
    {
        Result.Players.AddRange(Lobby.GetPlayers());
        PushPropertyUpdate(PropertyName.Result, Result);
        
        Lobby.Instance.PlayerJoined += InstanceOnPlayerJoined;
    }

    protected override void _Destroy()
    {
        Lobby.Instance.PlayerJoined -= InstanceOnPlayerJoined;
        base._Destroy();
    }

    private void InstanceOnPlayerJoined(uint sender)
    {
        Result = new PlayerQueryResult(Lobby.GetPlayers());
        PushPropertyUpdate(PropertyName.Result, Result);
    }
}