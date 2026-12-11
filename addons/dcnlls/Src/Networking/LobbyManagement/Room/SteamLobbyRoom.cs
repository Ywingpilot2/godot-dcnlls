#if STEAM
using System.Diagnostics;
using System.Threading.Tasks;
using DCNLLS.Developer;
using Godot;
using Godot.Collections;
using GodotSteam;
using SteamMultiplayer;

namespace DCNLLS.Networking.LobbyManagement.Room;

public partial class SteamLobbyRoom : BaseLobbyRoom
{
    /// <summary>
    /// The Steam AppId
    /// </summary>
    public const int APP_ID = 480;

    public SteamMultiplayerPeer? Peer { get; private set; }
    public Steam.LobbyType LobbyType { get; set; } = Steam.LobbyType.FriendsOnly;
    public int MaxMembers { get; set; } = 12;
    public bool NoNagle { get; set; } = true;
    public bool NoDelay { get; set; } = true;
    public bool ServerRelay { get; set; } = false;
    public SteamMultiplayerPeer.DebugLevelEnum DebugLevel { get; set; } = SteamMultiplayerPeer.DebugLevelEnum.None;
    public long SteamLobbyId { get; set; } = 0;

    public static bool IsSteamRuntime => OS.HasEnvironment("DCNLLS_STEAM_RUNTIME") || OS.HasFeature("steam");

    public override void _Ready()
    {
        base._Ready();
        if (!OS.HasEnvironment("DCNLLS_STEAM_RUNTIME") && !OS.HasFeature("steam"))
            return;
        
        Dictionary dict = Steam.Instance.SteamInitEx(APP_ID);
        DeveloperConsole.PrintInfo($"Initialized steam, response: {dict}");
        bool running = Steam.Instance.IsSteamRunning();
        if (!running)
        {
            DeveloperConsole.PrintError("Steam is not running");
            return;
        }
        
        Lobby.LocalPlayerInfo.PlayerName = Steam.Instance.GetPersonaName();
        DeveloperConsole.PrintInfo($"Steam running for {Lobby.LocalPlayerInfo.PlayerName}({Steam.Instance.GetSteamId()})");
        
        Steam.Instance.InitAuthentication();
        Steam.Instance.InitRelayNetworkAccess();
        
        Steam.Instance.LobbyJoinedSignal += InstanceOnLobbyJoinedSignal;
        Steam.Instance.P2pSessionConnectFailSignal += InstanceOnP2pSessionConnectFailSignal;
        Steam.Instance.NetworkAuthenticationStatusSignal += InstanceOnNetworkAuthenticationStatusSignal;
        Steam.Instance.NetworkConnectionStatusChangedSignal += InstanceOnNetworkConnectionStatusChangedSignal;
        Steam.Instance.JoinRequestedSignal += InstanceOnJoinRequestedSignal;
        Steam.Instance.LobbyKickedSignal += InstanceOnLobbyKickedSignal;
        
        DeveloperConsole.RegisterCommand("CreateSteamLobby", Callable.From(() =>
        {
            Lobby.CreateLobby(this, "");
        }));
        DeveloperConsole.RegisterCommand("JoinSteamLobby", Callable.From<long>(id =>
        {
            SteamLobbyId = id;
            Lobby.Instance.JoinLobby(this, "");
        }));
    }

    private void InstanceOnLobbyKickedSignal(long lobbyId, long adminId, long dueToDisconnect)
    {
        Lobby.LeaveLobby();
    }

    private async void InstanceOnJoinRequestedSignal(long lobbyId, long steamId)
    {
        SteamLobbyId = lobbyId;
        await Lobby.Instance.JoinLobby(this, "");
    }

    private void InstanceOnNetworkConnectionStatusChangedSignal(long connectHandle, Dictionary connection, long oldState)
    {
        DeveloperConsole.PrintDebug($"---Connection status changed---\nhandle: {connectHandle}\nconnection: {connection}\noldState: {oldState}\n");
    }

    private void InstanceOnNetworkAuthenticationStatusSignal(long available, string debugMessage)
    {
        DeveloperConsole.PrintDebug($"Authentication status: {available}, message: {debugMessage}");
    }

    private void InstanceOnP2pSessionConnectFailSignal(long remoteSteamId, long sessionError)
    {
        DeveloperConsole.PrintError($"P2P session connect fail with {remoteSteamId}: {(Steam.P2pSessionError)sessionError}");
    }

    private void InstanceOnLobbyJoinedSignal(long lobby, long permissions, bool locked, long response)
    {
        DeveloperConsole.PrintDebug($"Joined lobby: {lobby}\nPermissions: {permissions}\nLocked: {locked}\nResponse: {response}\n");
        SteamLobbyId = lobby;
    }

    public override void _Process(double delta)
    {
        if (Steam.Instance.IsSteamRunning())
            Steam.Instance.RunCallbacks();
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

        Steam.Instance.CreateLobby((long)LobbyType, MaxMembers);
        SignalAwaiter awaiter = ToSignal(Steam.Instance, Steam.GDExtensionSignalName.LobbyCreated);

        await awaiter;
        Steam.Result result = awaiter.GetResult()[0].As<Steam.Result>();
        if (result != Steam.Result.Ok)
        {
            Lobby.Log($"Failed to create steam lobby: {result}");
            SteamLobbyId = 0;
            return TranslateError(result);
        }
        
        DeveloperConsole.PrintInfo("Steam lobby created");
            
        SteamMultiplayerPeer peer = SteamMultiplayerPeer.Instantiate();
        peer.NoNagle = NoNagle;
        peer.NoDelay = NoDelay;
        peer.ServerRelay = ServerRelay;
        
        Error error = peer.CreateHost();
        
        if (error != Error.Ok)
        {
            GD.PushError(error.ToString());
            Lobby.Log($"Failed to create lobby: {error}");
            SteamLobbyId = 0;
            return error;
        }
        
        DeveloperConsole.PrintInfo("Lobby created");
        Peer = peer;
        return Error.Ok;
    }

    public override async Task<Error> JoinLobby()
    {
        Debug.Assert(Peer == null);
        
        if (Lobby.IsNetworkConnected())
        {
            GD.PrintErr("Cannot join a lobby when you are already in one");
            DeveloperConsole.PrintError("Already in game, cannot join lobby");
            DeveloperConsole.PrintInfo("Consider using LeaveLobby to leave the current lobby?");
            return Error.AlreadyInUse;
        }
        
        Steam.Instance.JoinLobby(SteamLobbyId);
        SignalAwaiter awaiter = ToSignal(Steam.Instance, Steam.GDExtensionSignalName.LobbyJoined);

        await awaiter;
        Steam.Result result = awaiter.GetResult()[3].As<Steam.Result>();
        if (result != Steam.Result.Ok)
        {
            Lobby.Log($"Failed to join steam lobby: {result}");
            SteamLobbyId = 0;
            return TranslateError(result);
        }
        
        SteamMultiplayerPeer peer = SteamMultiplayerPeer.Instantiate();
        peer.NoNagle = NoNagle;
        peer.NoDelay = NoDelay;
        peer.ServerRelay = ServerRelay;
        Error error = peer.CreateClient(Steam.Instance.GetLobbyOwner(SteamLobbyId));
        if (error != Error.Ok)
        {
            GD.PushError(error.ToString());
            Lobby.Log($"Failed to join lobby: {error}");
            SteamLobbyId = 0;
            return error;
        }

        Peer = peer;
        return Error.Ok;
    }

    public override MultiplayerPeer? GetMultiplayerPeer()
    {
        return Peer;
    }
    
    private Error TranslateError(Steam.Result result)
    {
        switch (result)
        {
            case Steam.Result.Ok:
                return Error.Ok;
            
            case Steam.Result.ConnectFailed:
                return Error.CantConnect;
                
            case Steam.Result.InvalidParam:
                return Error.InvalidParameter;
                
            case Steam.Result.Busy:
                return Error.Busy;
                
            case Steam.Result.Blocked:
            case Steam.Result.LoggedInElsewhere:
            case Steam.Result.Banned:
            case Steam.Result.AccessDenied:
                return Error.Unauthorized;
                
            default:
                return Error.Failed;
        }
    }

    public override string GetLobbyName()
    {
        return "Lobby";
    }

    public override void LeaveLobby()
    {
        Steam.Instance.LeaveLobby(SteamLobbyId);
        SteamLobbyId = 0;
        Peer?.Close();
        Peer = null;
    }
}
#endif