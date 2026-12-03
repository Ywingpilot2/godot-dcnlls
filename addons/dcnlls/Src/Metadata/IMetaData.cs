using Godot;

namespace DCNLLS.Metadata;

public interface IMetaData
{
    [Export] public string MetaDataId { get; }
    
    public MetaData GetMetaData() => MetaDataManager.GetMetaData(MetaDataId);
}