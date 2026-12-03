using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Player;

[GlobalClass]
[Tool]
public partial class GetPlayerEntity : BaseEntity
{
    [InputProperty] public uint PlayerId;
    [OutputProperty] public PlayerInfo? Player;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.PlayerId)
        {
            Player = Lobby.GetPlayer(PlayerId);
            PushPropertyUpdate(PropertyName.Player);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}