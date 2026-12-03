using DCNLLS.Developer;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Logic.Level;

[GlobalClass]
[Tool]
public partial class ReloadLevelEntity : BaseEntity
{
    public override Realm Realm
    {
        get => Realm.Server;
        set
        {
        }
    }

    [EventInput]
    public void Reload()
    {
        if (!IsServer())
        {
            DeveloperConsole.PrintWarning("ReloadLevelEntity: Only the server can reload levels");
            return;
        }
        
        Lobby.Instance.ReloadGame();
    }
}