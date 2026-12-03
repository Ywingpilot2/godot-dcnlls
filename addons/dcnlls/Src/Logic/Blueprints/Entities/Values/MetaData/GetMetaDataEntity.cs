using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Metadata;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.MetaData;

[GlobalClass]
[Tool]
public partial class GetMetaDataEntity : BaseEntity
{
    [InputProperty] public int In;
    [OutputProperty] public bool IsDefault;
    [OutputProperty] public string Name;
    [OutputProperty] public string Description;
    [OutputProperty] public bool HasIcon;
    [OutputProperty] public Texture2D? Icon;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            In = value.AsInt32();
            Metadata.MetaData metaData = MetaDataManager.GetMetaData(In);

            IsDefault = metaData.IsDefault();
            Name = metaData.Name;
            Description = metaData.Description;
            HasIcon = metaData.Icon != null;
            Icon = metaData.Icon;
            
            PushPropertyUpdate(PropertyName.IsDefault);
            PushPropertyUpdate(PropertyName.Name);
            PushPropertyUpdate(PropertyName.Description);
            PushPropertyUpdate(PropertyName.HasIcon);
            PushPropertyUpdate(PropertyName.Icon);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}