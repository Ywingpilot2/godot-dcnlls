using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using DCNLLS.Collections;
using DCNLLS.Developer;
using DCNLLS.Levels;
using DCNLLS.Levels.Info;
using DCNLLS.Networking.LobbyManagement.Room;
using Godot;
using Godot.Collections;

namespace DCNLLS.Networking.LobbyManagement;

public partial class Lobby : Node
{
    public const string SETTINGS_PATH = "addons/dcnlls/lobby";
    public const string LOADING_SCENE_PATH = $"{SETTINGS_PATH}/loading_scene";
    public const string BOT_NAMES_PATH = $"{SETTINGS_PATH}/bot_names";
    public const string DEFAULT_LEVEL_PATH = $"{SETTINGS_PATH}/default_level";

    public static Lobby Instance { get; private set; } = null!;
    
    public static PlayerInfo LocalPlayerInfo { get; } = new PlayerInfo();
    
    /// <summary>
    /// The total number of players in the lobby
    /// </summary>
    public static int TotalPlayerCountActual => Instance._playerInfos.Count;
    
    /// <summary>
    /// The number of real(not bot) players
    /// </summary>
    public static int RealPlayerCount { get; private set; }
    
    /// <summary>
    /// The number of real(not bot) players that have loaded
    /// </summary>
    public static int PeersLoaded { get; private set; }
    private readonly NativeList<uint> _loadedPlayers = new NativeList<uint>();
    
    /// <summary>
    /// True if all the real(not bot) players have loaded
    /// </summary>
    public static bool AllPeersLoaded { get; private set; }
    
    /// <summary>
    /// The password of the Lobby
    /// </summary>
    public static string LobbyPassword { get; private set; } = "";
    
    /// <summary>
    /// True if the server has finished loading, otherwise false
    /// </summary>
    public static bool HasServerLoaded { get; private set; }
    
    /// <summary>
    /// True if the <see cref="LocalPlayerInfo"/> is host
    /// </summary>
    public static bool IsHost { get; private set; }
    
    /// <summary>
    /// Scene to instantiate when loading
    /// </summary>
    public PackedScene LoadingScene { get; set; } = ResourceLoader.Load<PackedScene>(ProjectSettings.GetSetting(LOADING_SCENE_PATH).AsString());
    
    /// <summary>
    /// Local reference to the <see cref="DCNLLS.Levels.LevelManager"/>
    /// </summary>
    public LevelManager LevelManager { get; set; } = LevelManager.Instance;
    
    /// <summary>
    /// Reference to the node which monitors the connection to the host. Will return dummy values if <see cref="IsHost"/> is true
    /// </summary>
    public ConnectionMonitor ConnectionMonitor { get; private set; }
    
    /// <summary>
    /// The <see cref="BaseLobbyRoom"/> used to create and manage the Lobby the <see cref="LocalPlayerInfo"/> is currently in.
    /// Null if no lobby has been created yet(i.ie the player is playing offline)
    /// </summary>
    public BaseLobbyRoom? LobbyRoom { get; private set; }
    private LanLobbyRoom? _lanLobby;

    /// <summary>
    /// An array of strings which will be sampled randomly when deciding the name of a bot.
    /// </summary>
    public Array<string> BotNames { get; set; } = ProjectSettings.GetSetting(BOT_NAMES_PATH).AsGodotArray<string>();

    #region Events

    [Signal]
    public delegate void PlayerJoinedEventHandler(uint sender);
    
    [Signal]
    public delegate void PlayerLeftEventHandler(uint sender);
    
    [Signal]
    public delegate void ServerCreatedEventHandler();
    
    [Signal]
    public delegate void ServerClosedEventHandler();
    
    [Signal]
    public delegate void ServerConnectedEventHandler();
    
    [Signal]
    public delegate void ServerLeftEventHandler();
    
    [Signal]
    public delegate void ServerDisconnectedEventHandler();
    
    [Signal]
    public delegate void ConnectionFailedEventHandler();
    
    [Signal]
    public delegate void SessionLogUpdatedEventHandler(string newText);
    
    [Signal]
    public delegate void OnPlayerLoadedEventHandler(uint id);
    
    [Signal]
    public delegate void AllPlayersLoadedEventHandler();

    [Signal]
    public delegate void OnJoiningPlayerLoadedEventHandler(uint id);
    
    [Signal]
    public delegate void LobbyCreatedEventHandler();

    [Signal]
    public delegate void LobbyJoinedEventHandler();
    
    [Signal]
    public delegate void LobbyLeftEventHandler();

    #endregion

    #region Notifications

    /// <summary>
    /// Notified when the <see cref="LocalPlayerInfo"/> has joined a server.
    /// </summary>
    public const int SERVER_JOIN_NOTIFICATION = 2500;
    /// <summary>
    /// Notified when the <see cref="LocalPlayerInfo"/> has left a server.
    /// </summary>
    public const int SERVER_LEAVE_NOTIFICATION = 2501;
    /// <summary>
    /// Notified when the server has been closed.
    /// </summary>
    public const int SERVER_DESTROYED_NOTIFICATION = 2502;
    
    /// <summary>
    /// Notified when a server has been created by the <see cref="LocalPlayerInfo"/>
    /// </summary>
    public const int SERVER_CREATED_NOTIFICATION = 2503;
    
    /// <summary>
    /// Notified when all players have finished loading
    /// </summary>
    public const int ALL_PLAYERS_LOADED_NOTIFICATION = 2504;
    
    /// <summary>
    /// Notified when a client was kicked by the server
    /// </summary>
    public const int CLIENT_KICKED_NOTIFICATION = 2505;
    
    /// <summary>
    /// Notified just before a client removes the current root scene in preparation for loading the next level. 
    /// </summary>
    public const int CLIENT_ABOUT_TO_LOAD = 2506;
    
    /// <summary>
    /// Notified when the load master begins loading
    /// </summary>
    public const int CLIENT_LOAD_BEGUN = 2507;
    
    /// <summary>
    /// Notified when a player has finished loading
    /// </summary>
    public const int PLAYER_LOADED_NOTIFICATION = 2508;
    
    /// <summary>
    /// Notified when a client has failed to connect to the server
    /// </summary>
    public const int CLIENT_CONNECTION_FAILED_NOTIFICATION = 2509;
    
    /// <summary>
    /// Notified just before the <see cref="LocalPlayerInfo"/> leaves the lobby
    /// </summary>
    public const int CLIENT_ABOUT_TO_LEAVE = 2510;
    
    /// <summary>
    /// Notified just before the <see cref="LocalPlayerInfo"/> closes the server
    /// </summary>
    public const int SERVER_ABOUT_TO_LEAVE = 2511;

    #endregion
    
    /// <summary>
    /// The Steam AppId
    /// </summary>
    public const int APP_ID = 480;
    
    /// <summary>
    /// The maximum number of players which can be connected to the server
    /// </summary>
    public const int MAX_CONNECTIONS = 16;
    
    /// <summary>
    /// The maximum number of clients allowed on a single client(non-host) connected to the server. For the server this number is always unlimited.
    /// Useful for allowing splitscreen or local coop features to work in online multiplayer.
    /// </summary>
    internal const int MAX_CLIENTS_NETWORK = 1;
    
    /// <summary>
    /// The ID of the default level to load. Used for when errors occur.
    /// </summary>
    public static string DefaultLevelId = ProjectSettings.GetSetting(DEFAULT_LEVEL_PATH).AsString();
    
    private readonly NativeDictionary<uint, PlayerInfo> _playerInfos = new NativeDictionary<uint, PlayerInfo>();
    
    /// <summary>
    /// If true, the game is currently loading.
    /// </summary>
    private bool _loadingStage;
    private uint _botCount;

    /// <summary>
    /// The number of bots in the lobby. This can only be set when <see cref="IsHost"/> is true.
    /// </summary>
    public static uint BotCount
    {
        get => Instance.BotCountInstance;
        set => Instance.BotCountInstance = value;
    }
    
    public uint BotCountInstance
    {
        get => _botCount;
        set
        {
            if (!Multiplayer.IsServer())
            {
                GD.PrintErr("BotCount can only be set on the server!");
                return;
            }
            
            SetBotCount(value);
        }
    }

    #region Player Querying

    /// <summary>
    /// Gets a copy of the list of real(not bot) players currently loaded.
    /// </summary>
    /// <returns>A list which contains the IDs of all the players which are currently loaded</returns>
    public static NativeList<uint> GetLoadedPlayers() => [.. Instance._loadedPlayers];

    /// <summary>
    /// Checks whether the sending netId has the authority to conduct an action
    /// </summary>
    /// <param name="expectedPlayerId">The player with authority</param>
    /// <param name="netId">The network identifier whos authority is being checked. Defaults to Multiplayer.GetUniqueId()</param>
    /// <returns>True if the netId is the expected player, false if its an impersonator</returns>
    public static bool ClientAuthority(uint expectedPlayerId, int netId = -1)
    {
        if (netId == -1)
        {
            if (Instance?.Multiplayer == null)
                return true;
            
            netId = Instance.Multiplayer.GetUniqueId();
        }
        
        PlayerInfo? playerInfo = GetPlayer(expectedPlayerId);
        if (playerInfo == null)
            return false;

        if (!GetPlayersOnNetwork(netId).Contains(playerInfo))
            return false;
        
        return true;
    }

    /// <summary>
    /// Gets the latency of a player
    /// </summary>
    /// <param name="playerId">The player to query latency of</param>
    /// <returns>The latency(packet round trip time) of the player to the server, recorded in milliseconds</returns>
    /// <seealso cref="PlayerInfo"/>
    public static ulong GetPlayerLatency(uint playerId)
    {
        if (!HasPlayer(playerId))
            return 0;
        
        return GetPlayer(playerId)!.Latency;
    }

    /// <summary>
    /// Gets the packet loss of a player
    /// </summary>
    /// <param name="playerId">The player to query packet loss of</param>
    /// <returns>The packet loss of a player(percentage of packets sent to the server which are received) as a 0-1 value</returns>
    /// <seealso cref="PlayerInfo"/>
    public static double GetPlayerPacketLoss(uint playerId)
    {
        if (!HasPlayer(playerId))
            return 0;
        
        return GetPlayer(playerId)!.PacketLoss;
    }

    /// <summary>
    /// Whether the specified player is a bot
    /// </summary>
    /// <param name="playerId">The player to query</param>
    /// <returns>True if the player is a bot. True if they are a bot, else false.</returns>
    /// <remarks>Returns false if the player does not exist</remarks>
    /// <seealso cref="BotCount"/>
    /// <seealso cref="PlayerInfo"/>
    public static bool IsBot(uint playerId)
    {
        if (!HasPlayer(playerId))
            return false;

        return GetPlayer(playerId)!.IsBot;
    }

    /// <summary>
    /// Whether a player of the specified player id exists
    /// </summary>
    /// <param name="playerId">The player to find</param>
    /// <returns>True if there is a player in the lobby with the requested id, false if otherwise.</returns>
    /// <seealso cref="PlayerInfo"/>
    /// <seealso cref="GetPlayer"/>
    public static bool HasPlayer(uint playerId)
    {
        return Instance._playerInfos.ContainsKey(playerId);
    }

    /// <summary>
    /// Gets the <see cref="PlayerInfo"/> with a matching id
    /// </summary>
    /// <param name="playerId">The id to search for</param>
    /// <returns>Null if no <see cref="PlayerInfo"/> has a matching id, else a player with a matching id</returns>
    /// <seealso cref="PlayerInfo"/>
    /// <seealso cref="HasPlayer"/>
    public static PlayerInfo? GetPlayer(uint playerId)
    {
        if (!HasPlayer(playerId))
            return null;
        
        return Instance._playerInfos[playerId];
    }

    /// <summary>
    /// Gets the first player with a matching name.
    /// Do NOT use in production, as multiple players can have the same name. instead use player identifiers from <see cref="PlayerInfo"/>s
    /// </summary>
    /// <param name="name">The name of the player to find</param>
    /// <returns>null if no players with the specified name are found, otherwise returns a player with a matching name</returns>
    /// <seealso cref="PlayerInfo"/>
    /// <seealso cref="GetPlayer"/>
    /// <seealso cref="GetPlayersWithName"/>
    public static PlayerInfo? GetFirstPlayerWithName(string name)
    {
        Array<PlayerInfo> playersWithName =  GetPlayersWithName(name);
        if (playersWithName.Count == 0)
            return null;
        
        return playersWithName[0];
    }
    
    /// <summary>
    /// Gets a list of players with a name that matches the requested name.
    /// </summary>
    /// <param name="name">The name to search for</param>
    /// <returns>A list of players in the lobby with a matching name</returns>
    /// <seealso cref="PlayerInfo"/>
    /// <seealso cref="GetFirstPlayerWithName"/>
    /// <seealso cref="GetPlayer"/>
    public static Array<PlayerInfo> GetPlayersWithName(string name)
    {
        Array<PlayerInfo> players = new Array<PlayerInfo>();
        foreach (PlayerInfo player in GetPlayers())
        {
            if (player.PlayerName == name)
                players.Add(player);
        }
        
        return players;
    }

    /// <summary>
    /// Gets a list of players on the specified network id
    /// </summary>
    /// <param name="netId">The network id to query for players</param>
    /// <param name="includeBots">Whether to include bots in the search</param>
    /// <returns>A list of players with the specified network id</returns>
    /// <seealso cref="PlayerInfo"/>
    /// <seealso cref="GetPlayer"/>
    /// <seealso cref="IsBot"/>
    /// <seealso cref="MultiplayerApi"/>
    public static NativeList<PlayerInfo> GetPlayersOnNetwork(int netId, bool includeBots = true)
    {
        NativeList<PlayerInfo> players = new NativeList<PlayerInfo>();
        foreach (PlayerInfo player in GetPlayers())
        {
            if (player.NetworkId == netId)
                players.Add(player);
        }
        
        return players;
    }

    /// <summary>
    /// Legacy, redirects to <see cref="GetPlayer"/>. Use <see cref="GetPlayer"/> instead for finding players.
    /// </summary>
    [Obsolete]
    public static PlayerInfo? GetPlayerInfo(uint playerId)
    {
        return GetPlayer(playerId);
    }

    /// <summary>
    /// Gets the network id of the specified player
    /// </summary>
    /// <param name="playerId">The player to find the network id of</param>
    /// <returns>0 if the player doesn't exist, otherwise the network id of the player</returns>
    /// <seealso cref="PlayerInfo"/>
    /// <seealso cref="GetPlayersOnNetwork"/>
    /// <seealso cref="MultiplayerApi"/>
    public static int GetNetworkId(uint playerId)
    {
        PlayerInfo? info = GetPlayer(playerId);
        if (info == null)
            return 0;
        
        return info.NetworkId;
    }

    /// <summary>
    /// Gets the name of the specified player
    /// </summary>
    /// <param name="playerId">The player to find the name of</param>
    /// <returns>Null if the player doesn't exist, otherwise the name of the player</returns>
    public static string? GetPlayerName(uint playerId)
    {
        PlayerInfo? info = GetPlayer(playerId);
        if (info == null)
            return null;
        
        return info.PlayerName;
    }
    
    /// <summary>
    /// Returns a list of all the players in the game.
    /// </summary>
    /// <remarks>This list is copied from the internal list of player infos, instead of a direct reference.</remarks>
    public static NativeList<PlayerInfo> GetPlayers(bool bots = true, bool players = true)
    {
        NativeList<PlayerInfo> playersFound = new NativeList<PlayerInfo>();
        foreach (PlayerInfo playerInfo in Instance._playerInfos.Values)
        {
            if (playerInfo.IsBot && !bots)
                continue;
                
            if (!playerInfo.IsBot && !players)
                continue;
                
            playersFound.Add(playerInfo);
        }

        return playersFound;
    }

    /// <summary>
    /// Gets the host of the current lobby
    /// </summary>
    /// <returns>The host of the lobby</returns>
    /// <seealso cref="PlayerInfo"/>
    public static PlayerInfo GetHost()
    {
        foreach (PlayerInfo info in GetPlayersOnNetwork(1))
        {
            if (info.IsHost)
                return info;
        }
        
        Debug.Assert(LocalPlayerInfo.IsHost, "LocalPlayerInfo.IsHost");
        return LocalPlayerInfo;
    }

    #endregion

    #region Logic

    static Lobby()
    {
        OS.SetEnvironment("SteamAppId", APP_ID.ToString());
        OS.SetEnvironment("SteamGameId", APP_ID.ToString());
    }

    public override void _EnterTree()
    {
        Instance = this;
        Multiplayer.PeerConnected += MultiplayerOnPeerConnected;
        Multiplayer.PeerDisconnected += MultiplayerOnPeerDisconnected;
        Multiplayer.ConnectedToServer += MultiplayerOnConnectedToServer;
        Multiplayer.ServerDisconnected += MultiplayerOnServerDisconnected;
        Multiplayer.ConnectionFailed += MultiplayerOnConnectionFailed;
        RegisterPlayer(LocalPlayerInfo);

#if STEAM
        if (OS.HasEnvironment("DCNLLS_STEAM_RUNTIME") || OS.HasFeature("steam"))
        {
            SteamLobbyRoom lobbyRoom = new SteamLobbyRoom();
            AddChild(lobbyRoom);
        }
#endif
        
        DeveloperConsole.RegisterCommand("KickPlayer", Callable.From<uint>(u => KickPlayer(u)));
        DeveloperConsole.RegisterCommand("BanPlayer", Callable.From<uint>(u => KickPlayer(u, true)));
        DeveloperConsole.RegisterCommand("LeaveLobby", Callable.From(() => LeaveLobby()));
        DeveloperConsole.RegisterCommand("JoinIp", Callable.From<string>(ip => JoinLobby(ip)));
        DeveloperConsole.RegisterCommand(Callable.From(JoinLobby));
        DeveloperConsole.RegisterCommand(Callable.From(CreateLobby));
        DeveloperConsole.RegisterCommand("Username", Callable.From(GetUsername), Callable.From<string>(SetUsername));
        DeveloperConsole.RegisterCommand(Callable.From(ReloadGame));
        DeveloperConsole.RegisterCommand("ListLevels", Callable.From(() =>
        {
            foreach (LevelInfo levelInfo in LevelManager.LevelInfos)
            {
                DeveloperConsole.Print(levelInfo.LevelName);
            }
        }));
        DeveloperConsole.RegisterCommand("Load", Callable.From<string, string>(LoadGame));
        DeveloperConsole.RegisterCommand("BotCount", this, PropertyName.BotCountInstance);
        DeveloperConsole.RegisterCommand("Players", Callable.From(PrintPlayers));
        DeveloperConsole.RegisterCommand("LoadBots", Callable.From<string, string, uint>(LoadGame));
        DeveloperConsole.RegisterCommand("Reload", Callable.From(ReloadGame));
        DeveloperConsole.RegisterCommand("GetPlayerId", Callable.From<string>(name =>
        {
            Array<PlayerInfo> players = GetPlayersWithName(name);
            if (players.Count == 0)
            {
                DeveloperConsole.PrintInfo("No players found with name: " + name);
                return;
            }

            if (players.Count == 1)
            {
                DeveloperConsole.Print($"Id: {players[0].PlayerId}");
                return;
            }
            
            DeveloperConsole.PrintInfo("Multiple players found with specified Id, in order:");
            foreach (PlayerInfo player in players)
            {
                DeveloperConsole.Print($"{player.PlayerName}: {player.PlayerId}");
            }
        }));
        DeveloperConsole.RegisterCommand("WhoIs", Callable.From<uint>(playerId =>
        {
            PlayerInfo? playerInfo = GetPlayerInfo(playerId);
            if (playerInfo == null)
            {
                DeveloperConsole.PrintInfo("No one...");
                return;
            }
            
            DeveloperConsole.Print($"Name: {playerInfo.PlayerName}");
            DeveloperConsole.Print($"Id: {playerInfo.PlayerId}");
            DeveloperConsole.Print($"IsHost: {playerInfo.IsHost}");
            DeveloperConsole.Print($"IsBot: {playerInfo.IsBot}");
            DeveloperConsole.Print($"Latency: {playerInfo.Latency}");
            DeveloperConsole.Print($"PacketLoss: {playerInfo.PacketLoss}");
        }));
        DeveloperConsole.RegisterCommand(Callable.From<uint>(SetBotCount));

        ConnectionMonitor = new ConnectionMonitor() { Name = "ConnectionInfo" };
        CallDeferred(Node.MethodName.AddChild, ConnectionMonitor);

        _lanLobby = new LanLobbyRoom();
        CallDeferred(Node.MethodName.AddChild, _lanLobby);
        
        DeveloperConsole.RegisterCommand("CreateLanLobby", Callable.From<string>(pass => _ = CreateLobby(_lanLobby, pass)));
        DeveloperConsole.RegisterCommand("JoinLanLobby", Callable.From<string, string>((ip, pass) =>
        {
            _lanLobby.IpAddress = ip;
            JoinLobby(_lanLobby, pass);
        }));
    }

    private ulong _previousDelta;
    private double _decimalCollector;
    public override void _PhysicsProcess(double delta)
    {
        if (!Multiplayer.IsServer())
        {
            // Lazy way of doing "clock synchronization"
            _currentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds() - _lobbyCreationTime;
            // ulong deltaLatency = GetDeltaLatency();
            // if (deltaLatency == _previousDelta)
            // {
            //     deltaLatency = 0;
            // }
            //
            // _previousDelta = deltaLatency;
            // long deltaMs = (long)(delta * 1000);
            // _currentTime += deltaMs + (long)deltaLatency;
            // _decimalCollector += (delta * 1000) - deltaMs;
            // if (_decimalCollector >= 1)
            // {
            //     _currentTime += 1;
            //     _decimalCollector -= 1;
            // }
            //
            // return;
        }
        
        if (_loadingStage && PeersLoaded == RealPlayerCount)
        {
            Rpc(MethodName.EmitAllPlayersLoaded, true);
            GD.Print($"{TotalPlayerCountActual} players loaded");
            _loadingStage = false;
        }
        else if (_loadingStage)
        {
            Rpc(MethodName.EmitAllPlayersLoaded, false); // TODO: Better way of handling this, this costs a lot of networking!
            Rpc(MethodName.EmitServerLoaded, HasServerLoaded);
        }

        if (_lobbyCreationTime != 0)
            _currentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds() - _lobbyCreationTime;
    }

    public override void _Process(double delta)
    {
        if (Multiplayer == null)
            return;
        
        IsHost = Multiplayer.IsServer();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
            LeaveLobby(false);
    }

    #region Connection Events
    
    private void MultiplayerOnConnectedToServer()
    {
        GD.Print("Connected to server");
        LocalLog("Connected to host");
        RpcId(1, MethodName.RequestServerDetails, LevelManager.LoadedLevelInfo?.NetworkSerialize() ?? new Dictionary(), LocalPlayerInfo.NetworkSerialize(), LobbyPassword, DateTimeOffset.Now.ToUnixTimeMilliseconds());
        EmitSignal(SignalName.ServerConnected);
    }
    
    private async void MultiplayerOnPeerConnected(long id)
    {
        GD.Print($"Connected to peer {id}");
        if (!Multiplayer.IsServer())
            return;

        await ToSignal(GetTree().CreateTimer(DeveloperConsole.GetConvar("InitialLobbyTimeout", 2)), Timer.SignalName.Timeout);

        if (GetPlayersOnNetwork((int)id).Count == 0)
        {
            Multiplayer.MultiplayerPeer.DisconnectPeer((int)id);
        }
    }

    #endregion

    #region Disconnection Events
    
    private void MultiplayerOnConnectionFailed()
    {
        LeaveLobby();
        GD.Print("Connection failed");
        Log("Connection to host failed");
        
        GetTree().Root.PropagateNotification(CLIENT_CONNECTION_FAILED_NOTIFICATION);
        EmitSignal(SignalName.ConnectionFailed);
    }

    private void MultiplayerOnServerDisconnected()
    {
        LeaveLobby();
        GD.Print("Server disconnected");
        Log("Disconnected from host");
        GetTree().Root.PropagateNotification(CLIENT_KICKED_NOTIFICATION);
    }

    private void MultiplayerOnPeerDisconnected(long id)
    {
        if (!Multiplayer.IsServer())
            return;

        foreach (PlayerInfo playerInfo in GetPlayersOnNetwork((int)id))
        {
            Rpc(MethodName.UnregisterPlayer, playerInfo.PlayerId);
        }
    }

    #endregion

    #region Commands

    private static void PrintPlayers()
    {
        foreach (PlayerInfo playerInfo in GetPlayers())
        {
            if (playerInfo != LocalPlayerInfo)
                DeveloperConsole.Print(playerInfo.ToString());
            else
                DeveloperConsole.Print(playerInfo + " (You)");
        }
    }

    private static string GetUsername() => LocalPlayerInfo.PlayerName;

    private void SetUsername(string username)
    {
        if (IsNetworkConnected())
        {
            DeveloperConsole.Print("Cannot set username while connected to a network");
            return;
        }
        
        string old = LocalPlayerInfo.PlayerName;
        LocalPlayerInfo.PlayerName = username;
        
        DeveloperConsole.Print($"Changed username from {old} to {username}");
    }

    #endregion

    #endregion

    #region Player Registration

    private void RegisterPlayer(PlayerInfo playerInfo)
    {
        if (!HasPlayer(playerInfo.PlayerId))
            AddPlayerInfo(playerInfo);

        Dictionary raw = playerInfo.NetworkSerialize();
        if (Multiplayer.IsServer())
        {
            foreach (int peer in Multiplayer.GetPeers())
            {
                RpcId(peer, MethodName.SendPlayerInfo, raw);
            }
        }
        else
        {
            RpcId(1, MethodName.RequestSendPlayerInfo, raw);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestSendPlayerInfo(Dictionary raw)
    {
        if (!Multiplayer.IsServer())
            return;
        
        PlayerInfo info = PlayerInfo.CreatePlayerInfo(raw);
        if (!ValidatePlayerInfo(info))
            return;
        
        AddPlayerInfo(info);
        foreach (int peer in Multiplayer.GetPeers())
        {
            if (peer == Multiplayer.GetRemoteSenderId())
                continue;
            
            RpcId(peer, MethodName.SendPlayerInfo, raw);
        }
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SendPlayerInfo(Dictionary raw)
    {
        PlayerInfo playerInfo = PlayerInfo.CreatePlayerInfo(raw);
        if (HasPlayer(playerInfo.PlayerId))
            return;
        
        AddPlayerInfo(playerInfo);
    }

    private void AddPlayerInfo(PlayerInfo playerInfo)
    {
        _playerInfos.Add(playerInfo.PlayerId, playerInfo);
        if (!playerInfo.IsBot)
            RealPlayerCount++;
        
        EmitSignal(SignalName.PlayerJoined, playerInfo.PlayerId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void RequestServerDetails(Dictionary loadedLevel, Dictionary seralizedPlayer, string password, long clientTime)
    {
        if (!Multiplayer.IsServer())
            return;

        if (password != LobbyPassword)
        {
            GD.Print("Client sent invalid password, kicking...");
            
            Multiplayer.MultiplayerPeer.DisconnectPeer(Multiplayer.GetRemoteSenderId());
            return;
        }
        
        PlayerInfo requestingPlayer = PlayerInfo.CreatePlayerInfo(seralizedPlayer);
        if (!ValidatePlayerInfo(requestingPlayer))
        {
            DeveloperConsole.Print($"Client sent invalid player: {requestingPlayer}");
            Multiplayer.MultiplayerPeer.DisconnectPeer(Multiplayer.GetRemoteSenderId());
            return;
        }

        RpcId(Multiplayer.GetRemoteSenderId(), MethodName.SyncLobbyCreationTime, _lobbyCreationTime);
        RpcId(Multiplayer.GetRemoteSenderId(), MethodName.SyncServerTime, GetLobbyTimeMsec(), clientTime);
        
        RegisterPlayer(requestingPlayer);
        foreach (PlayerInfo playerInfo in _playerInfos.Values)
        {
            RpcId(Multiplayer.GetRemoteSenderId(), MethodName.SendPlayerInfo, playerInfo.NetworkSerialize());
        }

        if (LevelManager.LoadedLevelInfo != null)
        {
            LoadLevelInfo clientInfo = new LoadLevelInfo();
            clientInfo.NetworkDeserialize(loadedLevel);
            
            LoadLevelInfo loadInfo = (LoadLevelInfo)LevelManager.LoadedLevelInfo.Duplicate();
            loadInfo.WaitForServer = false;
            
            if (!loadInfo.Equals(clientInfo))
            {
                _loadingStage = true;
                RpcId(Multiplayer.GetRemoteSenderId(), MethodName.LoadGameRpc, loadInfo.NetworkSerialize());
                while (!_loadedPlayers.Contains(requestingPlayer.PlayerId))
                {
                    await ToSignal(this, SignalName.OnPlayerLoaded);
                }
                
                Rpc(MethodName.EmitJoiningPlayerLoaded, requestingPlayer.PlayerId);
            }
        }
    }

    private bool ValidatePlayerInfo(PlayerInfo info)
    {
        if (info.NetworkId != Multiplayer.GetRemoteSenderId())
            return false;
        
        NativeList<PlayerInfo> infos = GetPlayersOnNetwork(Multiplayer.GetRemoteSenderId());
        if (infos.Count > MAX_CLIENTS_NETWORK && Multiplayer.GetRemoteSenderId() != 1)
            return false;

        if (LobbyRoom != null && !LobbyRoom.ValidatePlayerInfo(info))
            return false;

        return true;
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable, CallLocal = true)]
    private void UnregisterPlayer(uint playerId)
    {
        if (playerId == LocalPlayerInfo.PlayerId)
        {
            GD.PushError("Cannot unregister local player");
            return;
        }

        if (GetPlayerInfo(playerId) is not { IsBot: true })
            RealPlayerCount--;
        
        EmitSignal(SignalName.PlayerLeft, playerId);
        _playerInfos.Remove(playerId);
    }

    private void UnregisterAllPlayers()
    {
        if (!Multiplayer.IsServer())
        {
            GD.PushError("Cannot unregister all players as a client");
            return;
        }
        
        NativeList<PlayerInfo> playerInfos = GetPlayers();
        foreach (PlayerInfo playerInfo in playerInfos)
        {
            if (playerInfo.PlayerId == LocalPlayerInfo.PlayerId)
                continue;
            
            UnregisterPlayer(playerInfo.PlayerId);
        }
    }

    #endregion

    #region Lobby Handling

    /// <summary>
    /// Leaves the current lobby. If you are the host, this will close the lobby.
    /// </summary>
    /// <param name="defaultLevel">Whether to return to the default level</param>
    public static void LeaveLobby(bool defaultLevel = true)
    {
        bool server = LocalPlayerInfo.IsHost;
        if (server)
        {
            Instance.GetTree().Root.PropagateNotification(SERVER_ABOUT_TO_LEAVE);
        }
        else
        {
            Instance.GetTree().Root.PropagateNotification(CLIENT_ABOUT_TO_LEAVE);
        }
        
        Instance.DisconnectFromLobby();
        
        GD.Print($"Left the lobby. IsHost: {server}");
        if (server)
        {
            Log("Closed Lobby");
            Instance.EmitSignal(SignalName.ServerClosed);
            Instance.GetTree().Root.PropagateNotification(SERVER_DESTROYED_NOTIFICATION);
        }
        else
        {
            Log("Left Lobby");
            Instance.GetTree().Root.PropagateNotification(SERVER_LEAVE_NOTIFICATION);
            Instance.EmitSignal(SignalName.ServerLeft);
        }

        Instance.EmitSignalLobbyLeft();
        if (defaultLevel && Instance.LevelManager.LoadedLevelInfo?.LevelId != DefaultLevelId)
        {
            Instance.CallDeferred(MethodName.LoadGame, new LoadLevelInfo(DefaultLevelId));
        }
    }

    /// <summary>
    /// Kicks a player from the game, removing them from the lobby. If ban is set to true, they will not be allowed to join back.
    /// </summary>
    /// <param name="playerId">The player to kick</param>
    /// <param name="ban">Whether the specified player can join back to the server after being kicked</param>
    public static void KickPlayer(uint playerId, bool ban = false)
    {
        if (!Instance.Multiplayer.IsServer())
            return;

        if (playerId == LocalPlayerInfo.PlayerId)
        {
            DeveloperConsole.PrintWarning("Why are you hitting yourself?");
            return;
        }
        
        Instance.LogTo("You have been kicked", GetNetworkId(playerId));
        Instance.LobbyRoom?.KickPlayer(playerId, ban);
    }

    #region Joining

    #region ENet

    /// <summary>
    /// Joins a lobby hosted locally on the machine. Mostly used for debugging
    /// </summary>
    public async void JoinLobby()
    {
        ENetLobbyRoom room = new ENetLobbyRoom();
        AddChild(room);
        
        await JoinLobby(room, "");
    }
    
    /// <summary>
    /// Joins a lobby via <see cref="ENetPacketPeer"/> on the specified ip address
    /// </summary>
    public Task<Error> JoinLobby(string ip)
    {
        ENetLobbyRoom room = new ENetLobbyRoom();
        room.IpAddress = ip;
        AddChild(room);
        
        return JoinLobby(room, ip);
    }

    /// <summary>
    /// Joins the lobby using the <see cref="BaseLobbyRoom"/> using the specified password. If the password is wrong, the player will be kicked. 
    /// </summary>
    /// <remarks>This will return Error.Ok regardless of if the player gets the password wrong</remarks>
    public async Task<Error> JoinLobby(BaseLobbyRoom room, string password)
    {
        if (IsNetworkConnected())
        {
            DeveloperConsole.Print("Already in game");
        }

        Error error = await room.JoinLobby();
        if (error != Error.Ok)
            return error;

        MultiplayerPeer? peer = room.GetMultiplayerPeer();
        if (peer == null)
            return Error.Unavailable;

        LobbyRoom = room;
        PostLobbyJoinInitialization(room.GetLobbyName(), password, peer);
        return Error.Ok;
    }

    #endregion

    private async void PostLobbyJoinInitialization(string whoJoining, string password, MultiplayerPeer peer)
    {
        Multiplayer.MultiplayerPeer = peer;
        DeveloperConsole.Print($"Connecting to lobby {whoJoining}");
        Log($"Connecting to {whoJoining}...");
        ConnectToLobby(password);
        GetTree().Root.PropagateNotification(SERVER_JOIN_NOTIFICATION);
        
        DeveloperConsole.Print("Checking connection...");
        
        EmitSignalLobbyJoined();
        await ToSignal(GetTree().CreateTimer(DeveloperConsole.GetConvar("InitialLobbyTimeout", 2)), Timer.SignalName.Timeout);
        
        
        if (!IsInstanceValid(peer) || peer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected)
        {
            DisconnectFromLobby();
            EmitSignalLobbyLeft();
            Log("Failed to establish connection to host");
            DeveloperConsole.Print("Connection timed out");
            GetTree().Root.PropagateNotification(CLIENT_CONNECTION_FAILED_NOTIFICATION);
            return;
        }
        
        DeveloperConsole.Print("Connection has been established");
    }

    #endregion

    #region Creation

    #region ENet
    
    /// <summary>
    /// Creates a lobby on the local machine. Mostly used for debugging
    /// </summary>
    public static async void CreateLobby()
    {
        ENetLobbyRoom room = new ENetLobbyRoom();
        Instance.AddChild(room);
        
        await CreateLobby(room, "");
    }
    
    /// <summary>
    /// Creates a lobby with the specified <see cref="BaseLobbyRoom"/>
    /// </summary>
    public static async Task<Error> CreateLobby(BaseLobbyRoom lobbyRoom, string password)
    {
        Error error = await lobbyRoom.CreateLobby();
        if (error != Error.Ok)
            return error;
        
        Instance.Multiplayer.MultiplayerPeer = lobbyRoom.GetMultiplayerPeer();
        Instance.PostLobbyInitialization(password, lobbyRoom);
        Instance.LobbyRoom = lobbyRoom;
        return Error.Ok;
    }

    #endregion

    private void PostLobbyInitialization(string password, BaseLobbyRoom room)
    {
        DeveloperConsole.Print($"Created lobby {room.GetLobbyName()}");
        _lobbyCreationTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        ConnectToLobby(password);
        Log("Lobby created");
        
        GetTree().Root.PropagateNotification(SERVER_CREATED_NOTIFICATION);
        EmitSignalLobbyCreated();
    }

    #endregion

    #region Local Player Connection
    
    /// <summary>
    /// Whether the Lobby is connected to an outside lobby. This is used to determine various networking features, primarily useful for figuring out whether the game is in online or offline play.
    /// </summary>
    /// <returns>True if we are connected via an outside network, false if we are offline.</returns>
    public static bool IsNetworkConnected()
    {
        if (Instance == null)
            return false;
        
        return Instance.Multiplayer.MultiplayerPeer is not OfflineMultiplayerPeer && Instance.Multiplayer.HasMultiplayerPeer();
    }

    private void DisconnectFromLobby()
    {
        LobbyRoom?.LeaveLobby();
        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
        UnregisterAllPlayers();
        LocalPlayerInfo.IsHost = true;
        LocalPlayerInfo.NetworkId = 1;
        LobbyPassword = "";
        LobbyRoom = null;
        _lobbyCreationTime = 0;
        _currentTime = 0;
        
        GD.Print("Disconnected from lobby");
    }

    private void ConnectToLobby(string password)
    {
        GD.Print("Connecting to lobby");
        LocalPlayerInfo.NetworkId = Multiplayer.GetUniqueId();
        LocalPlayerInfo.IsHost = LocalPlayerInfo.NetworkId == 1;
        LobbyPassword = password;
    }

    #endregion

    #endregion
    
    #region Statistics
    
    private long _lobbyCreationTime;
    private long _currentTime;

    [Rpc]
    private void SyncLobbyCreationTime(long time)
    {
        _lobbyCreationTime = time;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void RequestServerTime(long clientTime)
    {
        RpcId(Multiplayer.GetRemoteSenderId(), MethodName.SyncServerTime, GetLobbyTimeMsec(), clientTime);
    }

    [Rpc]
    private void SyncServerTime(long currentTime, long clientTime)
    {
        long latency = (DateTimeOffset.Now.ToUnixTimeMilliseconds() - clientTime) / 2;
        _currentTime = currentTime + latency;
    }

    /// <summary>
    /// Gets the time that has passed since the lobby was created. Returns <see cref="Time.GetTicksMsec"/> if <see cref="IsNetworkConnected"/> is false
    /// </summary>
    public static long GetLobbyTimeMsec()
    {
        if (!IsNetworkConnected())
            return (long)Time.GetTicksMsec(); // TODO: this can cause overflows

        return DateTimeOffset.Now.ToUnixTimeMilliseconds() - Instance._lobbyCreationTime;
    }

    /// <summary>
    /// Gets the latency of the local player to the server
    /// </summary>
    /// 
    /// <seealso cref="GetPlayerLatency"/>
    public static ulong GetLatency()
    {
        return Instance.ConnectionMonitor.Latency / 2;
    }

    /// <summary>
    /// Gets the mean recorded latency
    /// </summary>
    public static ulong GetMeanLatency()
    {
        return Instance.ConnectionMonitor.MeanLatency / 2;
    }

    /// <summary>
    /// Gets the maximum recorded latency
    /// </summary>
    public static ulong GetMaxLatency()
    {
        return Instance.ConnectionMonitor.MaxLatency / 2;
    }

    /// <summary>
    /// Gets the delta(change in) latency between the current and previously recorded latency
    /// </summary>
    public static long GetDeltaLatency()
    {
        return Instance.ConnectionMonitor.DeltaLatency;
    }

    /// <summary>
    /// Gets the current latency variance
    /// </summary>
    public static long GetLatencyVariance()
    {
        return Instance.ConnectionMonitor.LatencyVariance;
    }

    /// <summary>
    /// Gets the mean of all the recorded latency variances
    /// </summary>
    public static long GetMeanLatencyVariance()
    {
        return Instance.ConnectionMonitor.MeanLatencyVariance;
    }

    /// <summary>
    /// Gets the maximum recorded latency variance
    /// </summary>
    public static long GetMaxLatencyVariance()
    {
        return Instance.ConnectionMonitor.MaxLatencyVariance;
    }
    
    /// <summary>
    /// Gets the packet loss of the local player to the server
    /// </summary>
    /// 
    /// <seealso cref="GetPlayerPacketLoss"/>
    public static ushort GetPacketLoss()
    {
        return (ushort)(Instance.ConnectionMonitor.PacketLossPercentage * 100);
    }

    #endregion

    #region Pseudo Players

    public static PlayerInfo AddBot(string? overrideName = null)
    {
        PlayerInfo bot = Instance.CreateBot(overrideName);
        Instance._botCount += 1;
        Instance.RegisterPlayer(bot);
        
        return bot;
    }

    public static bool DestroyBot(uint playerId)
    {
        PlayerInfo? info = GetPlayer(playerId);
        if (info == null)
            return false;

        if (!info.IsBot)
            return false;
        
        Instance.Rpc(MethodName.UnregisterPlayer, info.PlayerId);
        Instance._botCount -= 1;
        return true;
    }
    
    private void SetBotCount(uint botCount)
    {
        _botCount = botCount;
        NativeList<PlayerInfo> bots = GetPlayers(players: false);
        if (_botCount != bots.Count)
        {
            if (_botCount < bots.Count)
            {
                for (int i = 0; i < bots.Count; i++)
                {
                    if (i >= _botCount)
                        Rpc(MethodName.UnregisterPlayer, bots[i].PlayerId);
                }
            }
            else
            {
                for (int i = 0; i < _botCount; i++)
                {
                    if (i >= bots.Count)
                        RegisterPlayer(CreateBot());
                }
            }
        }
    }

    private PlayerInfo CreateBot(string? overrideName = null)
    {
        PlayerInfo bot = new PlayerInfo();
        bot.IsBot = true;
        if (overrideName == null)
            bot.PlayerName = BotNames[(int)(GD.Randi() % BotNames.Count)];
        else
            bot.PlayerName = overrideName;
        
        int others = GetPlayers().Count(info => info.PlayerName.StartsWith(bot.PlayerName));
        if (others != 0)
            bot.PlayerName += $"{others + 1}";
        
        return bot;
    }

    /// <summary>
    /// Removes all bots
    /// </summary>
    public void ClearBots()
    {
        BotCount = 0;
    }

    #endregion
    
    #region Logging

    public string LogHistory { get; private set; } = "";

    [Rpc(CallLocal = true, TransferChannel = 2)]
    private void EmitSessionLogUpdate(string message)
    {
        LogHistory += message + "\n";
        EmitSignal(SignalName.SessionLogUpdated, message);
    }

    /// <summary>
    /// Sends a text message to all players
    /// </summary>
    public static void Log(string message)
    {
        if (Instance == null)
            return;
        
        if (!IsNetworkConnected() || Instance.Multiplayer.IsServer())
        {
            Instance.Rpc(MethodName.EmitSessionLogUpdate, message);
        }
    }

    /// <summary>
    /// Sends a text message to a specific player
    /// </summary>
    public void LogTo(string message, int to)
    {
        RpcId(to, MethodName.EmitSessionLogUpdate, message);
    }

    /// <summary>
    /// Sends a text message which only appears to the local player(s)
    /// </summary>
    public void LocalLog(string message)
    {
        EmitSessionLogUpdate(message);
    }

    #endregion
    
    #region Scene Loading Logic
    
    public void LoadGame(LoadLevelInfo loadInfo)
    {
        if (!Multiplayer.IsServer())
        {
            DeveloperConsole.Print("Client does not have authority to do this action: LoadGame");
            return;
        }

        _loadingStage = true;
        Rpc(MethodName.LoadGameRpc, loadInfo.NetworkSerialize());
    }

    public void LoadGame(string scene, Dictionary args)
    {
        LoadGame(new LoadLevelInfo(scene, additionalArguments:args));
    }

    public void LoadGame(string scene, string mode)
    {
        LoadGame(new LoadLevelInfo(scene));
    }

    public void LoadGame(string scene, string mode, uint bots)
    {
        LoadGame(new LoadLevelInfo(scene, bots));
    }
    
    public void LoadGame(string scene)
    {
        LoadGame(new LoadLevelInfo(scene));
    }

    public void ReloadGame()
    {
        if (LevelManager.LoadedLevelInfo != null) 
            LoadGame(LevelManager.LoadedLevelInfo);
        else
            LoadGame(DefaultLevelId);
    }

    /// <summary>
    /// Tells the server and all clients to load the specified game scene
    /// </summary>
    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void LoadGameRpc(Dictionary args)
    {
        LogHistory = "";
        AllPeersLoaded = false;
        HasServerLoaded = false;
        PeersLoaded = 0;
        _loadedPlayers.Clear();
        LoadLevelInfo loadInfo = new LoadLevelInfo();
        loadInfo.NetworkDeserialize(args);
        LoadLevel(loadInfo);
    }
    
    /// <summary>
    /// Requests that a client change their currently loaded level to the specified <see cref="args"/>.
    /// If the args match the currently loaded level, the client will not load the level
    /// </summary>
    /// <param name="args">The serialized <see cref="LoadLevel"/></param>
    ///
    /// <remarks>This doesn't factor in any additional arguments, only what <see cref="LoadLevelInfo"/>.Equals() returns/</remarks>
    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestLoadGameRpc(Dictionary args)
    {
        LoadLevelInfo loadInfo = new LoadLevelInfo();
        loadInfo.NetworkDeserialize(args);
        
        if (!loadInfo.Equals(LevelManager.LoadedLevelInfo))
            LoadLevel(loadInfo);
    }

    private void LoadLevel(LoadLevelInfo loadInfo)
    {
        if (loadInfo.LevelId == DefaultLevelId && LevelManager.GetLevelInfo(loadInfo.LevelId) == null)
        {
            GD.PrintErr($"{loadInfo.LevelId} does not exist. Make sure your Default Level project setting is set to a level that exists in the LevelDatabase.");
        }
        
        GetTree().Root.PropagateNotification(CLIENT_ABOUT_TO_LOAD);
        
        LevelManager.LoadedLevelInfo = loadInfo;
        
        GD.Print($"Loading \"{loadInfo.LevelId}\" for client {LocalPlayerInfo.PlayerName}");
        GetTree().ChangeSceneToPacked(LoadingScene);
    }

    #endregion
    
    #region Player Loading Logic

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void PlayerLoaded()
    {
        foreach (PlayerInfo playerInfo in GetPlayersOnNetwork(Multiplayer.GetRemoteSenderId()))
        {
            string playerName = playerInfo.PlayerName;
            GD.Print($"Player {playerName} loaded");
            
            Rpc(MethodName.EmitPlayerLoaded, playerInfo.PlayerId);
        }
        PeersLoaded++;
    }

    internal static void OnServerLoaded(bool value)
    {
        if (!Instance.Multiplayer.IsServer())
            return;
        
        Instance.Rpc(MethodName.EmitServerLoaded, value);
        HasServerLoaded = true;
    }
    
    [Rpc(CallLocal = true, TransferChannel = 2)]
    private void EmitPlayerLoaded(uint playerId)
    {
        _loadedPlayers.Add(playerId);
        EmitSignal(SignalName.OnPlayerLoaded, playerId);
        GetTree().Root.PropagateNotification(PLAYER_LOADED_NOTIFICATION);
    }

    [Rpc(CallLocal = true, TransferChannel = 2)]
    private void EmitJoiningPlayerLoaded(uint playerId)
    {
        EmitSignalOnJoiningPlayerLoaded(playerId);
    }
    
    [Rpc(CallLocal = true, TransferChannel = 2)]
    private void EmitAllPlayersLoaded(bool balue)
    {
        if (balue)
        {
            AllPeersLoaded = true;
            GetTree().Root.PropagateNotification(ALL_PLAYERS_LOADED_NOTIFICATION);
            EmitSignal(SignalName.AllPlayersLoaded);
        }
        else
        {
            AllPeersLoaded = false;
        }
    }

    [Rpc(TransferChannel = 2)]
    private void EmitServerLoaded(bool value)
    {
        HasServerLoaded = value;
    }

    #endregion
}