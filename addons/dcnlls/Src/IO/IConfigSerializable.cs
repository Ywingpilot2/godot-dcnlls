namespace DCNLLS.IO;

public interface IConfigSerializable
{
    public virtual void _Save(BinaryConfig config)
    {
    }

    public void _Load(BinaryConfig config)
    {
    }
}