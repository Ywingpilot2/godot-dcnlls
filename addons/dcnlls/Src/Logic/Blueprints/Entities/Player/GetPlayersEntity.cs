using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking.LobbyManagement;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Player;

[GlobalClass]
[Tool]
public partial class GetPlayersEntity : BaseEntity
{
    [Export] public bool IncludeBots = true;
    [Export] public bool IncludePlayers = true;
    [OutputProperty] public Array Players = new Array();
    [OutputProperty] public int PlayerCount;

    public override void _Ready()
    {
        Lobby.Instance.PlayerJoined += InstanceOnPlayerJoined;
        Lobby.Instance.PlayerLeft += InstanceOnPlayerLeft;
        if (ValidPushContext())
        {
            Update();
        }
    }

    private void InstanceOnPlayerJoined(uint sender)
    {
        Update();
    }
    
    private void InstanceOnPlayerLeft(uint sender)
    {
        CallDeferred(MethodName.Update);
    }

    private void Update()
    {
        Players.Clear();
        foreach (PlayerInfo player in Lobby.GetPlayers(IncludeBots, IncludePlayers))
        {
            Players.Add(player);
        }
        
        PlayerCount = Players.Count;
        PushPropertyUpdate(PropertyName.Players);
        PushPropertyUpdate(PropertyName.PlayerCount);
    }

    protected override void _Destroy()
    {
        Lobby.Instance.PlayerJoined -= InstanceOnPlayerJoined;
        Lobby.Instance.PlayerLeft -= InstanceOnPlayerLeft;
    }
}