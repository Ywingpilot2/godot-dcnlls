using System.Diagnostics;
using System.Threading.Tasks;
using DCNLLS.Developer;
using Godot;
using Godot.Collections;

namespace DCNLLS.Networking.LobbyManagement.Room;

public partial class ENetLobbyRoom : BaseLobbyRoom
{
    public const int DEFAULT_PORT = 7000;
    public const string DEFAULT_SERVER_IP = "127.0.0.1"; // IPv4 localhost
    public const int KICK_DISCONNECT_DELAY = 5;
    
    public string IpAddress { get; set; } = DEFAULT_SERVER_IP;
    public int Port { get; set; } = DEFAULT_PORT;
    public Array<string> BannedIps { get; private set; } = new Array<string>();
    
    public ENetMultiplayerPeer? Peer { get; set; }

    public override async Task<Error> CreateLobby()
    {
        Debug.Assert(Peer == null);
        
        if (Lobby.IsNetworkConnected())
        {
            GD.PrintErr("Cannot create a lobby when you are already in one");
            DeveloperConsole.PrintError("Already in game, cannot create a lobby");
            DeveloperConsole.PrintInfo("Consider using LeaveLobby to leave the current lobby?");
            return Error.AlreadyInUse;
        }
        
        ENetMultiplayerPeer peer = new ENetMultiplayerPeer();
        Error error = peer.CreateServer(Port, Lobby.MAX_CONNECTIONS);
        if (error != Error.Ok)
        {
            GD.PushError(error.ToString());
            Lobby.Log($"Failed to create lobby: {error}");
            return error;
        }
        
        Peer = peer;
        return Error.Ok;
    }

    public override async Task<Error> JoinLobby()
    {
        Debug.Assert(Peer == null);
        
        if (string.IsNullOrEmpty(IpAddress))
        {
            DeveloperConsole.PrintError("Invalid IP address");
            GD.PushError($"Invalid server IP address: {IpAddress}");
            //Log($"A server with the IP Address '{serverIp}' could not be found, are you sure the IP address is correct?");
            Lobby.Log("The IP address cannot be blank");
            return Error.InvalidParameter;
        }
        
        DeveloperConsole.PrintInfo($"Joining lobby {IpAddress} on {Port}");
        ENetMultiplayerPeer peer = new ENetMultiplayerPeer();
        Error error = peer.CreateClient(IpAddress, Port);
        if (error != Error.Ok)
        {
            Lobby.Log($"Failed to join {IpAddress}");
            return error;
        }
        
        Peer = peer;
        return Error.Ok;
    }

    public override void LeaveLobby()
    {
        base.LeaveLobby();
        Peer?.Close();
        Peer = null;
    }

    public override MultiplayerPeer? GetMultiplayerPeer()
    {
        return Peer;
    }

    public override string GetLobbyName()
    {
        return IpAddress;
    }

    public override async void KickPlayer(uint playerId, bool ban)
    {
        Debug.Assert(Peer != null);
        
        if (ban)
        {
            BannedIps.Add(Peer.GetPeer(Lobby.GetNetworkId(playerId)).GetRemoteAddress());
        }
        
        for (int i = 0; i < KICK_DISCONNECT_DELAY; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        
        Peer.DisconnectPeer(Lobby.GetNetworkId(playerId));
    }
}