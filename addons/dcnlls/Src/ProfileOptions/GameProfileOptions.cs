using DCNLLS.Developer;
using DCNLLS.IO.Attributes;
using DCNLLS.Networking.LobbyManagement;
using Godot;
using Godot.Collections;
#if STEAM
using GodotSteam;
using DCNLLS.Networking.LobbyManagement.Room;
#endif

namespace DCNLLS.ProfileOptions;

[GlobalClass]
public partial class GameProfileOptions : BaseProfileOptions
{
    public override string ProfileName => "Game";
    [Serialized] [Export] public string Username = "Username";
    [Serialized] [Export] public Array<string> StartupCommands = new Array<string>();
    [Serialized] [Export] public Dictionary<string, Variant> StartupConvars = new Dictionary<string, Variant>();
    [Serialized] [Export] public int MaxFps = 60;
    
#if EXPORTRELEASE
    [Serialized] [Export] public bool DevConsoleEnabled = false;
#else
    [Serialized] [Export] public bool DevConsoleEnabled = true;
#endif

    public override void Setup()
    {
#if STEAM
        if (SteamLobbyRoom.IsSteamRuntime)
        {
            Username = Steam.Instance.GetPersonaName();
        }
#endif
    }

    private bool _started;
    public override void Apply()
    {
        base.Apply();
        Engine.MaxFps = MaxFps;
        Lobby.LocalPlayerInfo.PlayerName = Username;

        if (!_started)
        {
            foreach (string startupCommand in StartupCommands)
            {
                DeveloperConsole.Instance.EnterCommand(startupCommand);
            }

            foreach (string convarsKey in StartupConvars.Keys)
            {
                DeveloperConsole.SetConvar(convarsKey, StartupConvars[convarsKey]);
            }

            _started = true;
        }
    }
}