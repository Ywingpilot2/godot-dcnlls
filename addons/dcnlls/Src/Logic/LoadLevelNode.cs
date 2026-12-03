using DCNLLS.Developer;
using DCNLLS.Levels.Info;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic;

[GlobalClass]
public partial class LoadLevelNode : Node
{
    [Export] public LoadLevelInfo LoadLevelInfo { get; set; }

    public void LoadLevel()
    {
        if (!Multiplayer.IsServer())
        {
            DeveloperConsole.PrintError("Only the server can conduct this action");
            return;
        }
        
        Lobby.Instance.LoadGame(LoadLevelInfo);
    }
}