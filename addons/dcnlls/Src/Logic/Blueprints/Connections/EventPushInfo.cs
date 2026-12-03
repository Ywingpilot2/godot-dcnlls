using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Networking.LobbyManagement;

namespace DCNLLS.Logic.Blueprints.Connections;

public readonly record struct EventPushInfo(EventStack[]? CallStack, uint Player)
{
    public EventPushInfo(EventStack stackRoot, uint player) : this([stackRoot], player)
    {
    }

    public EventPushInfo(uint player) : this([], player)
    {
    }

    /// <summary>
    /// The player ID associated with this event push.
    /// </summary>
    /// <seealso cref="Lobby.GetPlayer"/>
    public uint Player { get; init; } = Player;

    public static EventPushInfo StackOnto(EventPushInfo previousPush, BaseEntity source, string sourceName, BaseEntity target, string targetName)
    {
        EventStack bottomStack = new EventStack($"{source.GetType().Name}.{sourceName}", $"{target.GetType().Name}.{targetName}");
        EventStack[] stack;
        if (previousPush.CallStack != null)
        {
            stack = 
            [
                .. previousPush.CallStack,
                bottomStack
            ];
        }
        else
        {
            stack = [bottomStack];
        }
        
        return previousPush with { CallStack = stack };
    }
}