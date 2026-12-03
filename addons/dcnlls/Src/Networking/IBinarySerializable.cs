using System.IO;

namespace DCNLLS.Networking;

public interface IBinarySerializable
{
    public void Serialize(BinaryWriter writer)
    {
        
    }

    public void Deserialize(BinaryReader reader)
    {
    }
}