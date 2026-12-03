using DCNLLS.Levels.Info;
using DCNLLS.Networking.LobbyManagement;
using Godot;

namespace DCNLLS.Developer.TestCase;

[GlobalClass]
public partial class TestCaseData : Resource
{
    [Export] public string TestName = "Test";
    [Export] public string TestDescription = "";

    [Export] public string LevelId = "";
    [Export] public string[] SubLevels = [];
    private TestCaseRunner? _runner;

    public void Setup()
    {
        _runner = DeveloperConsole.RegisterTestCase(TestName);
        _runner.OnTestBegun += RunnerOnOnTestBegun;
    }

    private void RunnerOnOnTestBegun()
    {
        LoadLevelInfo loadInfo = new LoadLevelInfo(LevelId);
        loadInfo.SubLevels = SubLevels;
        
        Lobby.Instance.CallDeferred(Lobby.MethodName.LoadGame, loadInfo);
    }
}