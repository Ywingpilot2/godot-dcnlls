using Godot;
using Godot.Collections;

namespace DCNLLS.Developer;

public partial class DevLogger : Logger
{
    public override void _LogMessage(string message, bool error)
    {
        if (!error)
            DeveloperConsole.PrintInfo(message);
    }

    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType,
        Array<ScriptBacktrace> scriptBacktraces)
    {
        ErrorType type = (ErrorType)errorType;
        string message = $"\"{code}\" at {file}:Ln{line}";
        if (type != ErrorType.Warning)
        {
            if (!string.IsNullOrEmpty(rationale))
                DeveloperConsole.PrintError($"{message}: {rationale}");
            else
                DeveloperConsole.PrintError(message);
        }
        else
        {
            if (!string.IsNullOrEmpty(rationale))
                DeveloperConsole.PrintError($"{message}: {rationale}");
            else
                DeveloperConsole.PrintWarning(message);
        }
        
        string trace = "";
        foreach (ScriptBacktrace backtrace in scriptBacktraces)
        {
            trace += backtrace.Format();
        }
            
        DeveloperConsole.Print($"[color=silver]At: {trace}[/color]\n\n");
    }
}