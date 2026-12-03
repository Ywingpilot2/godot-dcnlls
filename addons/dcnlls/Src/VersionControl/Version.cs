using System.IO;
using System.Linq;
using Godot;

#if TOOLS
using LibGit2Sharp;
#endif

namespace DCNLLS.VersionControl;

[GlobalClass]
[Tool]
public partial class Version : Resource
{
    public enum VersionKind
    {
        None = 0,
        Game = 1,
        Framework = 2
    }

    [Export] public VersionKind Kind = VersionKind.Game;
    [Export] public string Tag = "";
    [Export] public string Description = "";
    [Export] public string CommitHash = "";
    [Export] public string CommitMessage = "";
    [Export] public string CurrentBranch = "";

#if TOOLS
    public void SetEditorInfo()
    {
        string? dir = Path.GetDirectoryName(ProjectSettings.GlobalizePath(ResourcePath));
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            return;
            
        using (Repository repo = new Repository(dir))
        {
            Commit latestCommit = repo.Head.Tip;
            string describe = repo.Describe(latestCommit, new DescribeOptions { UseCommitIdAsFallback = true, Strategy = DescribeStrategy.All });
            Description = describe;
            CurrentBranch = repo.Head.FriendlyName;
            CommitHash = latestCommit.Id.ToString(7);
            CommitMessage = latestCommit.MessageShort;
                
            Tag? tag = repo.Tags.FirstOrDefault(t => t.Target.Id == latestCommit.Id);
            if (tag != null)
            {
                Tag = tag.FriendlyName;
            }
            else
            {
                Tag = "EDITOR";
            }
        }
    }
#endif
}