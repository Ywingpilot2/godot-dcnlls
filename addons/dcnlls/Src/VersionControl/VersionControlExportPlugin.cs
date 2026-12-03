#if TOOLS
using System.IO;
using System.Linq;
using Godot;
using LibGit2Sharp;

namespace DCNLLS.VersionControl;

[GlobalClass]
[Tool]
public partial class VersionControlExportPlugin : EditorExportPlugin
{
    private string[] _features;
    public override string _GetName()
    {
        return "A Version Control Export Pipeline";
    }

    public override ulong _GetCustomizationConfigurationHash()
    {
        return GD.Randi();
    }

    public override void _ExportBegin(string[] features, bool isDebug, string path, uint flags)
    {
        _features = features;
    }

    public override bool _BeginCustomizeResources(EditorExportPlatform platform, string[] features)
    {
        return true;
    }

    public override Resource? _CustomizeResource(Resource resource, string path)
    {
        if (resource is Version version)
        {
            string? dir = Path.GetDirectoryName(ProjectSettings.GlobalizePath(path));
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return null;
            
            using (Repository repo = new Repository(dir))
            {
                Commit latestCommit = repo.Head.Tip;
                string describe = repo.Describe(latestCommit, new DescribeOptions { UseCommitIdAsFallback = true, Strategy = DescribeStrategy.All });
                version.Description = describe;
                version.CurrentBranch = repo.Head.FriendlyName;
                version.CommitHash = latestCommit.Id.ToString(7);
                version.CommitMessage = latestCommit.MessageShort;
                
                Tag? tag = repo.Tags.FirstOrDefault(t => t.Target.Id == latestCommit.Id);
                if (tag != null)
                {
                    version.Tag = tag.FriendlyName;
                }
                else
                {
                    version.Tag = repo.Head.FriendlyName + "-" + version.CommitHash;
                }
            }

            return version;
        }
        
        return null;
    }
}
#endif