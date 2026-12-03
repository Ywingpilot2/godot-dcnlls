using Godot;

namespace DCNLLS.Developer.TestCase;

[GlobalClass]
public partial class TestCaseDatabase : Resource
{
    [Export] public TestCaseData[] TestCases = [];

    public void Setup()
    {
        foreach (TestCaseData testCase in TestCases)
        {
            testCase.Setup();
        }
    }
}