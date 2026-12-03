using System.Diagnostics;
using System.Threading.Tasks;
using DCNLLS.Developer;
using DCNLLS.Extensions;
using Godot;
using Godot.Collections;
using CollectionExtensions = System.Collections.Generic.CollectionExtensions;

namespace DCNLLS.Networking.LobbyManagement.Room;

public partial class LanLobbyRoom : ENetLobbyRoom, INetSerializable
{
    public const string DEST_ADDRESS = "255.255.255.255";
    public const int PORT = 8989;
    
    public LobbyRoomInformation RoomInfo { get; private set; } = new LobbyRoomInformation();
    public LobbyRoomInformation? ConnectedRoomInfo { get; private set; }
    private UdpServer _udpListener = new UdpServer();
    private PacketPeerUdp _udpSender = new PacketPeerUdp();
    
    private Dictionary<string, LobbyRoomInformation> _lobbyInfo = new Dictionary<string, LobbyRoomInformation>();
    
    public override void _Ready()
    {
        _udpListener.Listen(PORT);
        _udpSender.SetBroadcastEnabled(true);
        
        DeveloperConsole.RegisterCommand("GetLanRooms", Callable.From(() =>
        {
            DeveloperConsole.Print("Getting lan rooms");
            
            foreach (LobbyRoomInformation room in GetRooms())
            {
                DeveloperConsole.PrintInfo(room.ToString());
            }
        }));
        
        DeveloperConsole.RegisterCommand("LanTargetIp", this, ENetLobbyRoom.PropertyName.IpAddress);
        DeveloperConsole.RegisterCommand("LanTargetPort", this, ENetLobbyRoom.PropertyName.Port);
        DeveloperConsole.RegisterCommand("LanLobbyName", RoomInfo, LobbyRoomInformation.PropertyName.LobbyName);
        DeveloperConsole.RegisterCommand("RefreshLanRooms", Callable.From(RefreshRooms));
    }

    /// <summary>
    /// Returns an array of all the rooms found
    /// </summary>
    /// <returns>An array of all rooms found</returns>
    public Array<LobbyRoomInformation> GetRooms()
    {
        Array<LobbyRoomInformation> rooms = new Array<LobbyRoomInformation>();
        
        foreach (LobbyRoomInformation roomInfo in _lobbyInfo.Values)
        {
            rooms.Add(roomInfo);
        }
        
        return rooms;
    }

    /// <summary>
    /// Gets a room belonging to the specified ip
    /// </summary>
    /// <param name="ipAddress">The address to search for a room</param>
    /// <returns>Null if no room is found, else the information on the room</returns>
    public LobbyRoomInformation? GetRoom(string ipAddress)
    {
        return CollectionExtensions.GetValueOrDefault(_lobbyInfo, ipAddress);
    }
    
    /// <summary>
    /// Refreshes the list of rooms, removing rooms which are no longer available
    /// </summary>
    public void RefreshRooms()
    {
        _lobbyInfo.Clear();
        _udpListener.Stop();
        _udpListener.Listen(PORT);
    }

    public override void _Process(double delta)
    {
        _udpListener.Poll();
        
        if (Lobby.LocalPlayerInfo.IsHost && Peer != null && Peer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connected)
        {
            RoomInfo.NumberOfPlayers = Lobby.GetPlayers(bots: false).Count;
            RoomInfo.NumberOfBots = Lobby.GetPlayers(players:false).Count;
            RoomInfo.Port = Port;

            Dictionary cereal = RoomInfo.Serialize();
            _udpSender.SetDestAddress(DEST_ADDRESS, PORT);
            _udpSender.PutPacket(GD.VarToBytes(cereal));
        }
        else if (_udpListener.IsConnectionAvailable() && !Lobby.IsNetworkConnected())
        {
            PacketPeerUdp peer = _udpListener.TakeConnection();
            string ip = peer.GetPacketIP();
            Dictionary cereal = GD.BytesToVar(peer.GetPacket()).AsGodotDictionary();
            if (!_lobbyInfo.TryGetValue(ip, out LobbyRoomInformation? info))
            {
                info = new LobbyRoomInformation();
                _lobbyInfo[ip] = info;
            }
            
            info.Deserialize(cereal);
            if (info.Port == -1)
                return;
            
            info.LastSeenTime = Time.GetTicksMsec();
            info.IpAddress = ip;
        }
    }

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
        ConnectedRoomInfo = RoomInfo;
        return Error.Ok;
    }

    public override async Task<Error> JoinLobby()
    {
        Debug.Assert(Peer == null);
        
        if (string.IsNullOrEmpty(IpAddress) || !_lobbyInfo.TryGetValue(IpAddress, out LobbyRoomInformation? value))
        {
            DeveloperConsole.PrintError("Invalid IP address");
            GD.PushError($"Invalid server IP address: {IpAddress}");
            //Log($"A server with the IP Address '{serverIp}' could not be found, are you sure the IP address is correct?");
            Lobby.Log("The IP address cannot be blank");
            return Error.InvalidParameter;
        }
        
        Port = value.Port;
        DeveloperConsole.PrintInfo($"Joining lobby {IpAddress} on {Port}");
        
        ENetMultiplayerPeer peer = new ENetMultiplayerPeer();
        Error error = peer.CreateClient(IpAddress, Port);
        if (error != Error.Ok)
        {
            Lobby.Log($"Failed to join {IpAddress}");
            return error;
        }
        
        Peer = peer;
        ConnectedRoomInfo = _lobbyInfo[IpAddress];
        
        return Error.Ok;
    }

    public override string GetLobbyName()
    {
        if (ConnectedRoomInfo == null)
            return RoomInfo.LobbyName;
        
        return ConnectedRoomInfo.LobbyName;
    }

    public override void LeaveLobby()
    {
        Peer?.Close();
        Peer = null;
        ConnectedRoomInfo = null;
    }
}