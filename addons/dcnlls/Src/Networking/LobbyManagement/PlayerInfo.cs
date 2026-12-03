using Godot;
using Godot.Collections;

namespace DCNLLS.Networking.LobbyManagement;

public partial class PlayerInfo : RefCounted, INetSerializable
{
    [Signal]
    public delegate void ChangedEventHandler();
    
    public string PlayerName 
    { 
        get;
        set
        {
            field = value; 
            EmitSignalChanged();
        } 
    } = "Username";

    public uint PlayerId
    {
        get;
        set
        {
            field = value;
            EmitSignalChanged();
        }
    } = GD.Randi();

    public int NetworkId
    {
        get;
        set
        {
            field = value;
            EmitSignalChanged();
        }
    } = 1;

    public bool IsHost
    {
        get;
        set
        {
            field = value;
            EmitSignalChanged();
        }
    } = true;

    public bool IsBot
    {
        get;
        set
        {
            field = value;
            EmitSignalChanged();
        }
    }

    public ulong Latency;
    public double PacketLoss; 

    public Dictionary NetworkSerialize()
    {
        Dictionary dictionary = new Dictionary();
        dictionary.Add(nameof(PlayerName), PlayerName);
        dictionary.Add(nameof(PlayerId), PlayerId);
        dictionary.Add(nameof(NetworkId), NetworkId);
        dictionary.Add(nameof(IsBot), IsBot);
        dictionary.Add(nameof(IsHost), IsHost);
        dictionary.Add(nameof(Latency), Latency);
        dictionary.Add(nameof(PacketLoss), PacketLoss);
        
        return dictionary;
    }

    public void NetworkDeserialize(Dictionary dictionary)
    {
        if (dictionary.ContainsKey(nameof(PlayerName)))
            PlayerName = (string)dictionary[nameof(PlayerName)];
        
        if (dictionary.ContainsKey(nameof(PlayerId)))
            PlayerId = (uint)dictionary[nameof(PlayerId)];
        
        if (dictionary.ContainsKey(nameof(NetworkId)))
            NetworkId = (int)dictionary[nameof(NetworkId)];
        
        if (dictionary.ContainsKey(nameof(IsBot)))
            IsBot = (bool)dictionary[nameof(IsBot)];
        
        if (dictionary.ContainsKey(nameof(IsHost)))
            IsHost = (bool)dictionary[nameof(IsHost)];
        
        if (dictionary.ContainsKey(nameof(Latency)))
            Latency = (ulong)dictionary[nameof(Latency)];
        
        if (dictionary.ContainsKey(nameof(PacketLoss)))
            PacketLoss = (double)dictionary[nameof(PacketLoss)];
    }

    public static PlayerInfo CreatePlayerInfo(Dictionary rawPlayerInfo)
    {
        PlayerInfo playerInfo = new PlayerInfo();
        playerInfo.NetworkDeserialize(rawPlayerInfo);
        return playerInfo;
    }

    public override string ToString()
    {
        return $"{PlayerName}({PlayerId})";
    }
}