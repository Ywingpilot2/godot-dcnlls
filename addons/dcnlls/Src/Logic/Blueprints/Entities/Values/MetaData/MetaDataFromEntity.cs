using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Metadata;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.MetaData;

[GlobalClass]
[Tool]
public partial class MetaDataFromEntity : BaseEntity
{
    [InputProperty] public GodotObject? In;
    [OutputProperty] public int MetaDataId;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            GodotObject? gobject = value.Obj as GodotObject;
            
            Metadata.MetaData metaData;
            
            if (gobject is IMetaData metaGob)
            {
                metaData = MetaDataManager.GetMetaData(metaGob.MetaDataId);
            }
            else
            {
                metaData = MetaDataManager.GetDefaultMetaData();
            }

            MetaDataId = metaData.Identifier;
            PushPropertyUpdate(PropertyName.MetaDataId);
        }
        
        base._OnPropertyUpdate(property, value);
    }
}