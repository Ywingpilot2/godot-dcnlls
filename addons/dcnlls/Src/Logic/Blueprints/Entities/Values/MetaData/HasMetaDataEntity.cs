using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Metadata;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values.MetaData;

[GlobalClass]
[Tool]
public partial class HasMetaDataEntity : BaseEntity
{
    [InputProperty] public GodotObject? In;
    [OutputProperty] public bool Out;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.In)
        {
            GodotObject? gobject = value.Obj as GodotObject;
            Out = gobject is IMetaData metaGob && MetaDataManager.IsDefault(GD.Hash(metaGob.MetaDataId));
            PushPropertyUpdate(PropertyName.Out);
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}