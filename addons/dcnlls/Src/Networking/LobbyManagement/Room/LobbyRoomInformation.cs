using DCNLLS.IO.Attributes;
using Godot;
using Godot.Collections;

namespace DCNLLS.Networking.LobbyManagement.Room;

public partial class LobbyRoomInformation : RefCounted, INetSerializable
{
    public string IpAddress { get; set; }
    public ulong LastSeenTime { get; set; } = Time.GetTicksMsec();
    [Serialized] public string LobbyName = "My Lobby";
    [Serialized] public int NumberOfPlayers = 1;
    [Serialized] public int NumberOfBots = 1;
    [Serialized] public int Port = -1;
    [Serialized] public Dictionary LobbyMetadata = new Dictionary();

    public override string ToString()
    {
        return $"{LobbyName} ({IpAddress})";
    }
}