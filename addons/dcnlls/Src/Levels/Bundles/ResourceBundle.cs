using Godot;

namespace DCNLLS.Levels.Bundles;

[GlobalClass]
public partial class ResourceBundle : Resource
{
    [Export] public Resource[] SubResources { get; set; } = [];

    protected override void Dispose(bool disposing)
    {
        for (int i = 0; i < SubResources.Length; i++)
        {
            SubResources[i].Dispose();
        }

        SubResources = [];
        base.Dispose(disposing);
    }
}