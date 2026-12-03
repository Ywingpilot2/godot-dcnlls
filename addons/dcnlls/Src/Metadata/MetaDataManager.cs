using Godot;

namespace DCNLLS.Metadata;

public partial class MetaDataManager : Node
{
    public const string SETTINGS_PATH = "addons/dcnlls/meta";
    public const string METADATA_GROUPS_PATH = $"{SETTINGS_PATH}/database";

    private static readonly MetaDatabase MetaDatabase =
        ResourceLoader.Load<MetaDatabase>(ProjectSettings.GetSetting(METADATA_GROUPS_PATH).AsString());

    public static MetaData GetDefaultMetaData()
    {
        return MetaDatabase.DefaultMetaData;
    }

    public static MetaData GetMetaData(string identifier)
    {
        if (MetaDatabase.MetaDataSorted.TryGetValue(GD.Hash(identifier), out MetaData? metaData))
            return metaData;
        
        return MetaDatabase.DefaultMetaData;
    }
    
    public static MetaData GetMetaData(int identifier)
    {
        if (MetaDatabase.MetaDataSorted.TryGetValue(identifier, out MetaData? metaData))
            return metaData;
        
        return MetaDatabase.DefaultMetaData;
    }

    public static bool IsDefault(MetaData metaData)
    {
        return IsDefault(metaData.Identifier);
    }

    public static bool IsDefault(int identifier)
    {
        return identifier == MetaDatabase.DefaultMetaData.Identifier;
    }
}