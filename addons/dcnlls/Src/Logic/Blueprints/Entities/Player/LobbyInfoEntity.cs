using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Player;

public partial class LobbyInfoEntity : BaseEntity
{
    [InputProperty] [OutputProperty] public uint BotCount;
    [OutputProperty] public string Password = "";
    [OutputProperty] public PlayerInfo? Host;
    [OutputProperty] public bool IsNetworkConnected;
    
    public override void _Ready()
    {
        if (ValidPushContext())
            Update(true);
    }

    protected override void _Process(double delta)
    {
        Update();
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.BotCount)
        {
            BotCount = value.AsUInt32();
            Lobby.BotCount = BotCount;
            PushPropertyUpdate(property, value);
        }
        else
            base._OnPropertyUpdate(property, value);
    }

    private void Update(bool force = false)
    {
        if (force)
        {
            BotCount = Lobby.BotCount;
            Password = Lobby.LobbyPassword;
            Host = Lobby.GetHost();
            IsNetworkConnected = Lobby.IsNetworkConnected();
            return;
        }
        
        PushIfChanged(PropertyName.BotCount, Lobby.BotCount);
        PushIfChanged(PropertyName.Password, Lobby.LobbyPassword);
        PushIfChanged(PropertyName.Host, Lobby.GetHost());
        PushIfChanged(PropertyName.IsNetworkConnected, Lobby.IsNetworkConnected());
    }
}