using Godot;

namespace DCNLLS.Developer.TestCase;

public partial class TestCaseRunner : RefCounted
{
    [Signal]
    public delegate void OnTestBegunEventHandler();
    
    [Signal]
    public delegate void OnSuccessEventHandler();
    
    [Signal]
    public delegate void OnCompletionEventHandler(bool success);
    
    [Signal]
    public delegate void OnFailureEventHandler();

    public string TestName = "Test";
    public bool Active;
    public ulong TimeBegun;

    internal void Setup()
    {
        DeveloperConsole.RegisterCommand($"Test-{TestName}", Callable.From(TestBegun), this);
    }

    internal void Unsetup()
    {
        DeveloperConsole.UnregisterCommand($"Test-{TestName}");
    }

    internal void TestBegun()
    {
        if (Active)
        {
            DeveloperConsole.Print("Test already running");
            return;
        }
        
        Active = true;
        TimeBegun = Time.GetTicksMsec();
        
        DeveloperConsole.Print("Test started");
        EmitSignalOnTestBegun();
    }

    public void Success()
    {
        if (!Active)
            return;
        
        DeveloperConsole.Print($"Test succeeded after {(Time.GetTicksMsec() - TimeBegun) / 1000d} seconds");
        Active = false;
        EmitSignalOnSuccess();
        EmitSignalOnCompletion(true);
    }

    public void Failure()
    {
        if (!Active)
            return;
        
        DeveloperConsole.PrintError($"Test failed after {(Time.GetTicksMsec() - TimeBegun) / 1000d} seconds");
        Active = false;
        EmitSignalOnFailure();
        EmitSignalOnCompletion(false);
    }
}