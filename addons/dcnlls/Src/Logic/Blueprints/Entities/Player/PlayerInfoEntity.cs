using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Player;

[GlobalClass]
[Tool]
public partial class PlayerInfoEntity : BaseEntity
{
    [InputProperty] public PlayerInfo? PlayerInfo;
    [OutputProperty] public bool Exists;
    [OutputProperty] public string PlayerName = "";
    [OutputProperty] public uint PlayerId;
    [OutputProperty] public bool IsHost;
    [OutputProperty] public bool IsBot;
    [OutputProperty] public double Latency;
    [OutputProperty] public double PacketLoss;

    public override void _Ready()
    {
        if (ValidPushContext())
        {
            Lobby.Instance.PlayerLeft += InstanceOnPlayerLeft;
            Update();
        }
    }

    protected override void _Destroy()
    {
        Lobby.Instance.PlayerLeft -= InstanceOnPlayerLeft;
        PlayerInfo?.Changed -= Update;
    }

    private void InstanceOnPlayerLeft(uint sender)
    {
        if (PlayerInfo == null)
            return;
        
        if (sender != PlayerInfo.PlayerId)
            return;
        
        PlayerInfo = null;
        Update();
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.PlayerInfo)
        {
            if (PlayerInfo != null)
            {
                PlayerInfo.Changed -= Update;
            }
            
            PlayerInfo = value.As<PlayerInfo>();
            if (PlayerInfo != null)
                PlayerInfo.Changed += Update;
            Update();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private void Update()
    {
        if (PlayerInfo == null)
        {
            Exists = false;
            PlayerName = "";
            IsHost = false;
            IsBot = false;
            PlayerId = 0;
            Latency = 0;
            PacketLoss = 1;
            PushAllUpdates();
            return;
        }
        
        Exists = true;
        PlayerName = PlayerInfo.PlayerName;
        PlayerId = PlayerInfo.PlayerId;
        IsHost = PlayerInfo.IsHost;
        IsBot = PlayerInfo.IsBot;
        Latency = PlayerInfo.Latency;
        PacketLoss = PlayerInfo.PacketLoss;
        PushAllUpdates();
    }
}