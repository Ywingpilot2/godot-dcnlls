using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Player;

[GlobalClass]
[Tool]
public partial class LocalPlayerEntity : BaseEntity
{
    public override Realm Realm
    {
        get => Realm.Client;
        set
        {
        }
    }

    [OutputProperty] public PlayerInfo? PlayerInfo;
    [OutputProperty] public string PlayerName = "";
    [OutputProperty] public uint PlayerId;
    [OutputProperty] public bool IsHost;

    public override void _Ready()
    {
        PlayerInfo = Lobby.LocalPlayerInfo;
        PlayerInfo.Changed += Update;
        Update();
        PushPropertyUpdate(PropertyName.PlayerInfo);
    }

    private void Update()
    {
        if (PlayerInfo == null)
        {
            PlayerName = string.Empty;
            PlayerId = 0;
            IsHost = false;
            
            PushPropertyUpdate(PropertyName.PlayerName);
            PushPropertyUpdate(PropertyName.PlayerId);
            return;
        }
        
        PlayerName = PlayerInfo.PlayerName;
        PlayerId = PlayerInfo.PlayerId;
        IsHost = PlayerInfo.IsHost;
        PushPropertyUpdate(PropertyName.PlayerName);
        PushPropertyUpdate(PropertyName.PlayerId);
    }

    protected override void _Destroy()
    {
        Lobby.LocalPlayerInfo.Changed -= Update;
        PlayerInfo = null;
    }
}