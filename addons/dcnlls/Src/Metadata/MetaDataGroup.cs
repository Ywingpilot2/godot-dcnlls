using Godot;

namespace DCNLLS.Metadata;

[GlobalClass]
public partial class MetaDataGroup : Resource
{
    [Export] public MetaData[] Items { get; set; } = [];

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Items = null;
    }
}