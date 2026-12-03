using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities;
using Godot;
using Godot.Collections;

namespace DCNLLS.Developer.TestCase;

[GlobalClass]
[Tool]
public partial class TestCaseEntity : BaseEntity
{
    [Export] public StringName TestName { get; set; } = "Test";

    private TestCaseRunner _runner;

    public override void _Ready()
    {
        _runner = DeveloperConsole.RegisterTestCase(TestName);
        _runner.OnTestBegun += StartTest;
        _runner.OnSuccess += OnSuccess;
        _runner.OnFailure += OnFailure;

        if (_runner.Active)
        {
            StartTest();
        }
    }

#if TOOLS
    public override string GetSubHeader()
    {
        return TestName;
    }
#endif

    public override Array<StringName> GetOutputEvents()
    {
        Array<StringName> events = base.GetOutputEvents();
        events.Add("OnTestStarted");
        events.Add("OnSuccess");
        events.Add("OnFailure");
        return events;
    }

    [EventInput]
    public void Success()
    {
        _runner.Success();
    }

    [EventInput]
    public void Failure()
    {
        _runner.Failure();
    }
    
    private void StartTest()
    {
        PushEvent("OnTestStarted", new EventPushInfo());
    }
    
    private void OnSuccess()
    {
        PushEvent("OnSuccess", new EventPushInfo());
    }
    
    private void OnFailure()
    {
        PushEvent("OnFailure", new EventPushInfo());
    }
}