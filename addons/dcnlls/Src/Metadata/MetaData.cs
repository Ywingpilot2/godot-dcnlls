using Godot;

namespace DCNLLS.Metadata;

[GlobalClass]
[Tool]
public partial class MetaData : Resource
{
    public int Identifier { get; set; }

    [Export]
    public string EditorIdentifier
    {
        get;
        set
        {
            field = value;
            ResourceName = value;
        }
    } = "";
    [Export(PropertyHint.MultilineText)] public string Name { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
    [Export] public Texture2D? Icon { get; set; }
    
    public bool IsDefault() => MetaDataManager.IsDefault(this);
}