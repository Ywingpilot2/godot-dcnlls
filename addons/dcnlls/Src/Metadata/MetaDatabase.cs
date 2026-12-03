using DCNLLS.Collections;
using Godot;

namespace DCNLLS.Metadata;

[GlobalClass]
public partial class MetaDatabase : Resource
{
    [Export]
    public MetaData DefaultMetaData { get; set; }
    
    [Export]
    public MetaDataGroup[] MetaDataGroups
    {
        get;
        set
        {
            field = value;
            MetaDataSorted = new NativeDictionary<int, MetaData>();
            
            DefaultMetaData.Identifier = GD.Hash(DefaultMetaData.EditorIdentifier);
            MetaDataSorted.Add(DefaultMetaData.Identifier, DefaultMetaData);
            foreach (MetaDataGroup group in field)
            {
                foreach (MetaData metaData in group.Items)
                {
                    metaData.Identifier = GD.Hash(metaData.EditorIdentifier);
                    MetaDataSorted.Add(metaData.Identifier, metaData);
                }
            }
        }
    } = [];
    
    public NativeDictionary<int, MetaData> MetaDataSorted = new NativeDictionary<int, MetaData>();
}