using System.Threading.Tasks;
using Godot;

namespace DCNLLS.Networking.LobbyManagement.Room;

public abstract partial class BaseLobbyRoom : Node
{
    public abstract Task<Error> CreateLobby();
    public abstract Task<Error> JoinLobby();
    public abstract MultiplayerPeer? GetMultiplayerPeer();
    public abstract string GetLobbyName();

    public virtual void LeaveLobby()
    {
        QueueFree();
    }

    public virtual void KickPlayer(uint playerId, bool ban)
    {
        Lobby.Instance.Multiplayer.MultiplayerPeer.DisconnectPeer(Lobby.GetNetworkId(playerId));
    }

    public virtual bool ValidatePlayerInfo(PlayerInfo info)
    {
        return true;
    }
}