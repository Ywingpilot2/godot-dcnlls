using Godot.Collections;

namespace DCNLLS.Networking;

public interface INetSerializable
{
    public Dictionary NetworkSerialize()
    {
        return new Dictionary();
    }

    public void NetworkDeserialize(Dictionary dictionary)
    {
    }
}