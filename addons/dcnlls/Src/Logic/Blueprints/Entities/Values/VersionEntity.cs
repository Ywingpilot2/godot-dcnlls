using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.VersionControl;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Values;

[GlobalClass]
[Tool]
public partial class VersionEntity : BaseEntity
{
    [Export] public Version? Version;
    [OutputProperty] public string Tag = "";
    [OutputProperty] public string Description = "";
    [OutputProperty] public string CommitHash = "";
    [OutputProperty] public string CommitMessage = "";
    [OutputProperty] public string CurrentBranch = "";

    public override void _Ready()
    {
        if (ValidPushContext() && Version != null)
        {
#if TOOLS
            Version.SetEditorInfo();
#endif
            
            Tag = Version.Tag;
            Description = Version.Description;
            CommitHash = Version.CommitHash;
            CommitMessage = Version.CommitMessage;
            CurrentBranch = Version.CurrentBranch;
            PushAllUpdates();
        }
    }
}