using DCNLLS.Developer;
using DCNLLS.Levels.Info;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Level;

[GlobalClass]
[Tool]
public partial class LoadLevelEntity : BaseEntity
{
    public override Realm Realm
    {
        get => Realm.Server;
        set
        {
        }
    }

    [InputProperty] [Export] public string LevelToLoad = "";
    [Export] public bool WaitForServer { get; set; } = true;
    [InputProperty] [Export] public uint BotCount;

    [EventInput]
    public void LoadLevel()
    {
        if (!IsServer())
        {
            DeveloperConsole.PrintWarning("LoadLevelEntity: This entity can only be used on the server.");
            return;
        }
        
        LoadLevelInfo info = new LoadLevelInfo(LevelToLoad, botCount: BotCount);
        info.WaitForServer = WaitForServer;
        Lobby.Instance.LoadGame(info);
    }
}