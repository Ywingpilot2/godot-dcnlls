using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DCNLLS.Collections;
using DCNLLS.Developer.Commands;
using DCNLLS.Extensions;
using DCNLLS.Networking.LobbyManagement;
using DCNLLS.Networking.Management;
using DCNLLS.Networking.Management.Sync;
using Godot;
using Godot.Collections;
using DCNLLS.Developer.TestCase;
using CollectionExtensions = System.Collections.Generic.CollectionExtensions;
using Environment = System.Environment;

namespace DCNLLS.Developer;

[GlobalClass]
public partial class DeveloperConsole : Node
{
    [Signal]
    public delegate void OnCommandLineMessageEventHandler(string message);

    public static DeveloperConsole Instance { get; private set; }
    public LogLevelFlags LogLevels { get; set; } = LogLevelFlags.Debug;

    public TestCaseDatabase? TestCaseDatabase { get; private set; }
    
    public enum LogLevelFlags
    {
        None = 0,
        Error = 1,
        Warning = 2,
        Debug = 3,
        Info =  4,
    }
    
    public static bool CheatsEnabled => Instance.Cheats;
    private static readonly string LogFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games",
            ProjectSettings.GetSetting("application/config/name").AsString(), "logs");

    private DevLogger Logger;
    
    private static readonly NativeDictionary<StringName, BaseCommand> Commands = new NativeDictionary<StringName, BaseCommand>();
    private static readonly NativeDictionary<string, TestCaseRunner> TestCases = new NativeDictionary<string, TestCaseRunner>();
    private static readonly NativeDictionary<string, Variant> Convars = new NativeDictionary<string, Variant>();
    private static readonly NativeDictionary<StringName, Variant> Monitors = new NativeDictionary<StringName, Variant>();
    private static readonly NativeDictionary<string, SyncRef<Variant>> SerVars = new NativeDictionary<string, SyncRef<Variant>>();

    public const string SETTINGS_PATH = "addons/dcnlls/developer";
    public const string TEST_DATABASE_PATH = $"{SETTINGS_PATH}/autotest_database";

    public static bool IsDebug()
    {
#if DEBUG || TOOLS
        return true;
#else
        return false;
#endif
    }

    #region Command Registration

    /// <summary>
    /// Registers a command to the console, exposing it to the user and allowing it to be invoked.
    /// </summary>
    /// <param name="command">The command to register. If a command with the same name exists already, it will be replaced.</param>
    /// <param name="owner">Optionally the owner of this command. If specified, the command will be freed when its owner is.</param>
    public static void RegisterCommand(BaseCommand command, GodotObject? owner = null)
    {
        if (command.Name is null)
        {
            GD.PrintErr("RegisterCommand: command name is null");
            return;
        }

        if (Engine.IsEditorHint())
            return;
        
        if (HasCommand(command.Name))
            Commands.Remove(command.Name);
        
        command.Owner = owner;
        Commands.Add(command.Name, command);
    }

    /// <summary>
    /// Registers a command to the console, exposing it to the user and allowing it to be invoked.
    /// </summary>
    /// <remarks>If a command with the same name exists already, it will be replaced.</remarks>
    /// <param name="callable">The method to execute when the command is called. The name of the command will be taken from the name of the method.</param>
    /// <param name="owner">Optionally the owner of this command. If specified, the command will be freed when its owner is.</param>
    public static  void RegisterCommand(Callable callable, GodotObject? owner = null)
    {
        RegisterCommand(callable.Delegate.Method.Name, callable, owner);
    }

    /// <summary>
    /// Registers a command to the console, exposing it to the user and allowing it to be invoked.
    /// </summary>
    /// <remarks>If a command with the same name exists already, it will be replaced.</remarks>
    /// <param name="name">The name of the command</param>
    /// <param name="callable">The callable to invoke when the command is called.</param>
    /// <param name="owner">Optional, the owner of this command. If specified, the command will be freed when its owner is.</param>
    public static  void RegisterCommand(StringName name, Callable callable, GodotObject? owner = null)
    {
        CallableCommand command = new CallableCommand();
        command.Name = name;
        command.Callable = callable;
        RegisterCommand(command, owner);
    }

    /// <summary>
    /// Registers a command to the console, exposing it to the user and allowing it to be invoked.
    /// </summary>
    /// <remarks>If a command with the same name exists already, it will be replaced.</remarks>
    /// <param name="gobject">The object this command belongs to</param>
    /// <param name="prop">The name of the property to get and/or set the value of when the command is invoked</param>
    public static  void RegisterCommand(GodotObject gobject, StringName prop)
    {
        RegisterCommand(prop, gobject, prop);
    }

    /// <summary>
    /// Registers a command to the console, exposing it to the user and allowing it to be invoked.
    /// </summary>
    /// <remarks>If a command with the same name exists already, it will be replaced.</remarks>
    /// <param name="name">The name of the command</param>
    /// <param name="gobject">The object this command belongs to</param>
    /// <param name="prop">The name of the property to get and/or set the value of when this command is invoked</param>
    public static  void RegisterCommand(StringName name, GodotObject gobject, StringName prop)
    {
        RegisterCommand(new PropertyCommand
        {
            Gobject = gobject,
            Name = name,
            PropName = prop,
            Owner = gobject
        });
    }

    /// <summary>
    /// Registers a command to the console, exposing it to the user and allowing it to be invoked.
    /// </summary>
    /// <remarks>If a command with the same name exists already, it will be replaced.</remarks>
    /// <param name="name">The name of the command</param>
    /// <param name="getter">The callable which gets the value of this command</param>
    /// <param name="setter">The callable which sets the value of this command</param>
    /// <param name="owner">Optional, the owner of this command. If specified, the command will be freed when its owner is.</param>
    public static void RegisterCommand(StringName name, Callable getter, Callable setter, GodotObject? owner = null)
    {
        RegisterCommand(new PropertyCallableCommand
        {
            GetCallable = getter,
            SetCallable = setter,
            Name = name,
            Owner = owner
        });
    }
    
    /// <returns>True if the console has a command with the specified name, false if no command exists.</returns>
    public static bool HasCommand(StringName name)
    {
        if (Engine.IsEditorHint())
            return false;
        
        return Commands.ContainsKey(name);
    }

    public static bool UnregisterCommand(StringName name)
    {
        if (!HasCommand(name))
            return false;
        
        Commands.Remove(name);
        return true;
    }

    #endregion

    #region Test Case Registration

    internal static TestCaseRunner RegisterTestCase(string testName)
    {
        if (TestCases.TryGetValue(testName, out TestCaseRunner? testCase))
            return testCase;
        
        TestCaseRunner runner = new TestCaseRunner();
        runner.TestName = testName;
        runner.Setup();
        TestCases.Add(testName, runner);
        return runner;
    }

    internal static void UnregisterTestCase(StringName testName)
    {
        if (TestCases.TryGetValue(testName, out TestCaseRunner? testCase))
        {
            testCase.Unsetup();
            TestCases.Remove(testName);
        }
    }

    #endregion

    #region Convar Registration

    private static void SetupConvar(string name, Variant value)
    {
        if (Convars.ContainsKey(name))
            return;

        ConvarCommand command = new ConvarCommand();
        command.Name = name;
        Convars[name] = value;
        RegisterCommand(command);
    }

    /// <summary>
    /// Sets the value of a Console Variable. 
    /// </summary>
    /// <param name="name">The name of the convar to set</param>
    /// <param name="value">The value to set the convar to</param>
    ///
    /// <remarks>Console Variables are client side values which can be changed in the Developer Console. Useful for debugging and fast iteration.</remarks>
    public static void SetConvar(string name, Variant value)
    {
        SetupConvar(name, value);
        Convars[name] = value;
    }

    /// <summary>
    /// Gets the current value of a Console Variable. 
    /// </summary>
    /// <param name="name">The name of the console variable to get</param>
    /// <param name="defaultValue">If the console variable does not exist, this will be the value it is created with</param>
    /// <returns>The current value of the convar, or the default value if it did not exist</returns>
    /// <remarks>Console Variables are client side values which can be changed in the Developer Console. Useful for debugging and fast iteration.</remarks>
    public static Variant GetConvar(string name, Variant defaultValue = default)
    {
        SetupConvar(name, defaultValue);
        if (Convars.TryGetValue(name, out Variant value))
            return value;
        
        Convars[name] = defaultValue;
        return defaultValue;
    }

    /// <summary>
    /// Gets the current value of a Console Variable. 
    /// </summary>
    /// <param name="name">The name of the console variable to get</param>
    /// <param name="defaultValue">If the console variable does not exist, this will be the value it is created with</param>
    /// <typeparam name="T">The type to expect</typeparam>
    /// <returns>The current value of the convar, or the default value if it did not exist</returns>
    /// <remarks>Console Variables are client side values which can be changed in the Developer Console. Useful for debugging and fast iteration.</remarks>
    public static T? GetConvar<[MustBeVariant]T>(string name, T? defaultValue = default)
    {
        SetupConvar(name, Variant.From(defaultValue));
        if (Convars.TryGetValue(name, out Variant value))
            return value.As<T>();
        
        Convars[name] = Variant.From(defaultValue);
        return defaultValue;
    }

    internal static Variant ReadConvar(StringName name)
    {
        return CollectionExtensions.GetValueOrDefault(Convars, name);
    }

    #endregion

    #region SerVar registration

    private static void SetupServar(string name, Variant value)
    {
        if (SerVars.ContainsKey(name))
            return;
        
        ServarCommand command = new ServarCommand();
        command.Name = name;
        SerVars[name] = NUT.GetRef(Instance, name, Variant.From(value));
        RegisterCommand(command);
    }

    /// <summary>
    /// Gets the current value of the Server Console Variable
    /// </summary>
    /// <param name="name">The name of the servar to get</param>
    /// <param name="defaultValue">The value to default to if it does not exist</param>
    /// <typeparam name="T">The type to expect</typeparam>
    /// <remarks>Server Console Variables, or servars, are values stored on the server which only the server has the authority to get. These values when set on the server are synced to all clients</remarks>
    public static T? GetServar<[MustBeVariant] T>(string name, T? defaultValue = default)
    {
        SetupServar(name, Variant.From(defaultValue));
        if (SerVars.TryGetValue(name, out SyncRef<Variant> value))
            return value.GetValue().As<T>();

        SerVars[name] = NUT.GetRef(Instance, name, Variant.From(defaultValue));
        return defaultValue;
    }

    /// <summary>
    /// Gets the current value of the Server Console Variable
    /// </summary>
    /// <param name="name">The name of the servar to get</param>
    /// <param name="defaultValue">The value to default to if it does not exist</param>
    /// <remarks>Server Console Variables, or servars, are values stored on the server which only the server has the authority to get. These values when set on the server are synced to all clients</remarks>
    public static Variant GetServar(string name, Variant defaultValue = default)
    {
        SetupServar(name, Variant.From(defaultValue));
        if (SerVars.TryGetValue(name, out SyncRef<Variant> value))
            return value.GetValue();

        SerVars[name] = NUT.GetRef(Instance, name, Variant.From(defaultValue));
        return defaultValue;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="name">The name of the servar to set</param>
    /// <param name="value">The value to set the servar to</param>
    /// <param name="defaultValue">The default value to create the servar with(if needed)</param>
    /// <typeparam name="T">The type of the value to set the servar to</typeparam>
    /// <returns>True if the value was set successfully, false if it wasn't.</returns>
    /// <remarks>Server Console Variables, or servars, are values stored on the server which only the server has the authority to get. These values when set on the server are synced to all clients</remarks>
    public static bool SetServar<[MustBeVariant] T>(string name, T? value, T? defaultValue = default)
    {
        SetupServar(name, Variant.From(defaultValue));
        if (!Instance.Multiplayer.IsServer())
        {
            PrintError("Only the server can set Servars.");
            return false;
        }

        if (SerVars.TryGetValue(name, out SyncRef<Variant> syncRef))
        {
            syncRef.SetValue(Variant.From(value));
            return true;
        }

        return false;
    }

    internal static Variant ReadServar(string name)
    {
        if (SerVars.TryGetValue(name, out SyncRef<Variant> value))
            return value.GetValue();

        return default;
    }

    #endregion

    /// <summary>
    /// Clears the debug text attached to a <see cref="Node3D"/>. By default, debug text is automatically cleared at the start of every frame.
    /// </summary>
    /// <seealso cref="AddDebugText"/>
    public static void ClearDebugText(Node3D node)
    {
#if !RELEASE
        DebugTextLabel? label = FindDebugText(node);
        if (label == null)
            return;
        
        label.Text = "";
#endif
    }

    /// <summary>
    /// Sets whether to auto clear debug text attached to a <see cref="Node3D"/>
    /// </summary>
    public static void SetAutoClearDebugText(Node3D node, bool value)
    {
#if !RELEASE
        DebugTextLabel? label = FindDebugText(node);
        if (label == null)
            return;
        
        label.AutoClearDebugText = value;
#endif
    }

    public static bool GetAutoClearDebugText(Node3D node)
    {
#if !RELEASE
        DebugTextLabel? label = FindDebugText(node);
        if (label == null)
            return false;
        
        return label.AutoClearDebugText;
#endif
    }

    /// <summary>
    /// Adds 2D GUI DebugText which follows a <see cref="Node3D"/> on the screen.
    /// </summary>
    /// <param name="node">The node to attach the DebugText to</param>
    /// <param name="text">The text to </param>
    /// <param name="convar">The convar which controls whether the debug text is visible</param>
    /// <param name="textSize">The size of the text's font on the screen</param>
    /// <param name="autoClear">By default, text is cleared at the start of every frame. Set this to false if you wish to control when it is cleared.</param>
    /// <remarks>This should be called every frame. If auto clear is false, then you must call <see cref="ClearDebugText"/> at the start of every update.</remarks>
    ///
    /// <seealso cref="ClearDebugText"/>
    /// <seealso cref="SetAutoClearDebugText"/>
    /// <seealso cref="GetConvar"/>
    public static void AddDebugText(Node3D node, string text, string? convar = null, int textSize = 32, bool autoClear = true)
    {
#if !RELEASE
        if (!string.IsNullOrEmpty(convar) &&  !GetConvar(convar, false))
            return;

        DebugTextLabel? label = FindDebugText(node);
        if (label == null)
        {
            label = new DebugTextLabel();
            node.AddChild(label);
        }

        label.AutoClearDebugText = autoClear;
        label.AttachTo = node;
        if (label.AutoClearDebugText)
            label.QueuedText.Add(text + "\n");
        else
            label.Text += text + "\n";
        
        if (label.LabelSettings == null)
            label.LabelSettings = new LabelSettings { FontSize = textSize };
#endif
    }

    private static DebugTextLabel? FindDebugText(Node3D node)
    {
#if !RELEASE
        foreach (Node child in node.GetChildren())
        {
            if (child is DebugTextLabel label)
                return label;
        }
        
        return null; 
#else
        return null;
#endif
    }

    private readonly StringBuilder _log = new StringBuilder();
    /// <summary>
    /// Print a generic message to the consoles log. This message will always be displayed, regardless of the log level.
    /// </summary>
    public static void Print(string message)
    {
        Instance.PrintSafe(message, message);
    }

    private const string InfoImagePath = "res://addons/dcnlls/Data/Icons/information.png";
    /// <summary>
    /// Print a message if the LogLevel is equal to or greater than Info
    /// </summary>
    public static void PrintInfo(string message)
    {
        if (Instance.LogLevels < LogLevelFlags.Info)
            return;
        
        Instance.PrintSafe($"[lb][color=skyblue][img=32x32]{InfoImagePath}[/img]info [/color][rb]   {message}", message);
    }

    /// <summary>
    /// Print a message if the LogLevel is equal to or greater than Debug
    /// </summary>
    public static void PrintDebug(string message)
    {
        if (Instance.LogLevels < LogLevelFlags.Debug)
            return;
        
        Instance.PrintSafe($"[lb][color=light_steel_blue][img=32x32]{InfoImagePath}[/img]debug [/color][rb]   {message}", message);
    }

    private const string WarningImagePath = "res://addons/dcnlls/Data/Icons/exclamation.png";
    /// <summary>
    /// Print a message if the LogLevel is equal to or greater than Warning
    /// </summary>
    public static void PrintWarning(string message)
    {
        if (Instance.LogLevels < LogLevelFlags.Warning)
            return;
        
        Instance.PrintSafe($"[lb][color=goldenrod][img=32x32]{WarningImagePath}[/img]warning [/color][rb]   {message}", message);
    }

    private const string ErrorImagePath = "uid://bly1ytus4d5cn";
    /// <summary>
    /// Print a message if the LogLevel is equal to or greater than Error
    /// </summary>
    public static void PrintError(string message)
    {
        if (Instance.LogLevels < LogLevelFlags.Error)
            return;
        
        Instance.PrintSafe($"[lb][color=firebrick][img=32x32]{ErrorImagePath}[/img]error [/color][rb]   {message}", message);
    }

    private RegEx? _regEx;
    private void PrintSafe(string message, string log)
    {
        if (OS.GetThreadCallerId() != OS.GetMainThreadId())
            CallDeferred(MethodName._Print, message, log);
        else
            _Print(message, log);
    }

    private void _Print(string message, string log)
    {
        DateTime now = DateTime.Now;
        EmitSignalOnCommandLineMessage($"[lb][color=tomato] {now.ToLongTimeString()} [/color][rb]   {message}");
        
        if (_regEx == null)
        {
            RegEx regEx = new RegEx();
            regEx.Compile(@"\[.*?\]");
            _regEx = regEx;
        }

        _log.AppendLine($"{_regEx.Sub(log, "", true)}");
    }

    internal Array<BaseCommand> GetCommands()
    {
        Array<BaseCommand> commands = new Array<BaseCommand>();
        foreach (BaseCommand command in Commands.Values)
        {
            commands.Add(command);
        }

        return commands;
    }

    #region Logic

    public override void _EnterTree()
    {
        Instance = this;

        string testDbPath = ProjectSettings.GetSetting(TEST_DATABASE_PATH, "Res://").AsString();
        if (ResourceLoader.Exists(testDbPath))
        {
            TestCaseDatabase = ResourceLoader.Load<TestCaseDatabase>(testDbPath);
            TestCaseDatabase.Setup();
        }
        
        RegisterCommand("help", Callable.From(HelpCommand));
        RegisterCommand(this, PropertyName.Cheats);
        RegisterCommand("quit", Callable.From(() => GetTree().Root.PropagateNotification((int)NotificationWMCloseRequest)));
        RegisterCommand("TimeScale", Callable.From(GetTimeScale), Callable.From<double>(SetTimeScale));
        RegisterCommand(Callable.From<string>(Echo));
        RegisterCommand(Callable.From<string, string, string>(Concat));
        RegisterCommand("ForceGarbageCollection", Callable.From(GC.Collect));
        
        RegisterCommand("PrintInfo", Callable.From<string>(PrintInfo));
        RegisterCommand("PrintWarning", Callable.From<string>(PrintWarning));
        RegisterCommand("PrintError", Callable.From<string>(PrintError));
        
        RegisterCommand("PrintLooseNodes", Callable.From(PrintOrphanNodes));
        
        RegisterCommand("CheckInPath", Callable.From<string>(path =>
        {
            foreach (string s in ResourceLoader.ListDirectory(path))
            {
                PrintDebug(s);
            }
        }));
        
        RegisterCommand("HasResource", Callable.From<string>(path => PrintDebug(ResourceLoader.Exists(path).ToString())));
        RegisterCommand("HasCache", Callable.From<string>(path => PrintDebug(ResourceLoader.HasCached(path).ToString())));
        RegisterCommand("PushError", Callable.From<string>(GD.PushError));
        RegisterCommand("PushWarning", Callable.From<string>(GD.PushWarning));
        RegisterCommand("helpS", Callable.From<string>(HelpSpecific));
        RegisterCommand("TestAllCases", Callable.From(TestAllCases));
        RegisterCommand("PrintPid", Callable.From(() =>
        {
            Print(OS.GetProcessId().ToString());
        }));
        
        RegisterCommand("PhysicsInterpolation", GetTree(), SceneTree.PropertyName.PhysicsInterpolation);
        RegisterCommand("LogLevel", Callable.From(() => Print(LogLevels.ToString())), Callable.From<string>(s =>
        {
            LogLevelFlags logLevel = Enum.Parse<LogLevelFlags>(s, true);
            LogLevels = logLevel;
        }));
        
        RegisterCommand(Callable.From(WriteLogs));
        
        RegisterCommand("SetConvar", Callable.From<string, Variant>(SetConvar));
        RegisterCommand("PrintTree", Callable.From<bool>(PrintTreeCmd));
        
        PackedScene control = ResourceLoader.Load<PackedScene>("res://addons/dcnlls/Data/DevConsoleControl.tscn");
        AddChild(control.Instantiate());

        Logger = new DevLogger();
        OS.AddLogger(Logger);
        Multiplayer.PeerConnected += MultiplayerOnPeerConnected;
        
        foreach (string cmdLine in OS.GetCmdlineArgs())
        {
            if (cmdLine.StartsWith("--cmd_enter"))
            {
                string[] split = cmdLine.SanitizedSplit('=', 2, StringSplitOptions.RemoveEmptyEntries);
                if (split.Length != 2)
                {
                    split = cmdLine.SanitizedSplit(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                }
            
                if (split.Length != 2)
                {
                    Print($"Invalid command line arguments: {split}");
                    continue;
                }
            
                string command = split[1].Trim();
                CallDeferred(MethodName.EnterCommand, command);
            }
            else if (cmdLine.StartsWith('-') && cmdLine.SanitizedContains("="))
            {
                string[] split = cmdLine.SanitizedSplit('=', 2, StringSplitOptions.RemoveEmptyEntries);
                
                string command = split[0].Trim().TrimStart('-');
                Variant value = GD.StrToVar(split[1].Trim());
                
                SetConvar(command, value);
            }
        }
    }

    private void MultiplayerOnPeerConnected(long id)
    {
        if (!Multiplayer.IsServer())
            return;
        
        RpcId((int)id, MethodName.SendCheatsRequest, Cheats);
    }

    public override void _Notification(int what)
    {
        switch ((long)what)
        {
            case Lobby.CLIENT_ABOUT_TO_LEAVE:
            case Lobby.SERVER_ABOUT_TO_LEAVE:
            case NotificationWMCloseRequest:
            case NotificationExitTree:
            case NotificationCrash:
            case NotificationPredelete:
            {
                WriteLogs();
            } break;
            case Lobby.SERVER_DESTROYED_NOTIFICATION:
            case Lobby.SERVER_JOIN_NOTIFICATION:
            {
                _cheats = false;
            } break;
            case Lobby.CLIENT_LOAD_BEGUN:
            {
                foreach (BaseCommand command in Commands.Values.ToList())
                {
                    if (command.Owner == null || IsInstanceValid(command.Owner))
                        continue;
                    
                    Commands.Remove(command.Name);
                    command.Cleanup();
                    command.Free();
                }
            } break;
        }
    }

    #endregion

    #region Commands

    private void PrintTreeCmd(bool pretty = true)
    {
        if (pretty)
            GetTree().Root.PrintTreePretty();
        else
            GetTree().Root.PrintTree();
    }

    private void WriteLogs()
    {
        if (!Directory.Exists(LogFilePath))
        {
            Directory.CreateDirectory(LogFilePath);
        }

        string path = Path.Combine(LogFilePath, DateTime.Now.ToString(CultureInfo.InvariantCulture).Replace("/", "-") + ".log");
        string log = _log.ToString();
        PrintInfo($"Writing log to {path}");
        File.WriteAllText(path, log);

        //$"{LogFilePath}/Latest.log"
        path = Path.Combine(LogFilePath, "Latest.log");
        if (Multiplayer is { MultiplayerPeer: not OfflineMultiplayerPeer })
        {
            if (Lobby.LocalPlayerInfo.IsHost)
                path = Path.Combine(LogFilePath, "LatestServer.log");
            else
                path = Path.Combine(LogFilePath, "LatestClient.log");
        }
                
        PrintInfo($"Writing log to {path}");
        File.WriteAllText(path, log);
    }

    private async void TestAllCases()
    {
        int totalCases = TestCases.Count;
        NativeList<string> failedCases = new NativeList<string>();

        foreach (TestCaseRunner caseData in TestCases.Values)
        {
            Print("-----------------------------------------------");
            Print($"Running Test Case {caseData.TestName}");
            Print("");
                
            caseData.TestBegun();

            Variant[] args = await ToSignal(caseData, TestCaseRunner.SignalName.OnCompletion);
            if (args[0].AsBool())
            {
                Print($"{caseData.TestName} successful!");
            }
            else
            {
                failedCases.Add(caseData.TestName);
                PrintError($"{caseData.TestName} failed!");
            }
                
            Print("");
            Print("-----------------------------------------------");
            Print("");
        }
            
        Print($"{totalCases - failedCases.Count}/{totalCases} test cases succeeded");
        if (failedCases.Count != 0)
        {
            Print("Failed cases:");
            foreach (string failedCase in failedCases)
            {
                Print($"    {failedCase}");
            }
        }
    }

    private void HelpCommand()
    {
        Print("Commands available:");
        foreach (BaseCommand command in Commands.Values.Order())
        {
            Print(command.ToString());
        }
    }

    private void HelpSpecific(string command)
    {
        if (!HasCommand(command.Trim()))
        {
            PrintInfo("The specified command does not exist");
            return;
        }
        
        BaseCommand selectedCommand = Commands[command.Trim()];
        Array<string> inputNames = selectedCommand.GetArgumentNames();
        Array<string> inputTypes = selectedCommand.GetArgumentTypes();
        
        string name = selectedCommand.Name + "(";
        
        for (int i = 0; i < inputNames.Count; i++)
        {
            string inputName = inputNames[i];
            string inputType = inputTypes[i];
            name += $"[color=sky_blue]{inputType}[/color] [color=light_slate_gray]{inputName}[/color], ";
        }

        name = name.TrimEnd(',', ' ');
        name += ")";
        PrintInfo($"Info on {name}");
        if (selectedCommand.Owner != null)
            PrintInfo($"Owner: {selectedCommand.Owner} ([color=sky_blue]{selectedCommand.Owner.GetInstanceId()}[/color])");
    }

    private void Echo(string str)
    {
        Print(str);
    }

    private string Concat(string str1, string str2)
    {
        return str1 + str2;
    }

    #region Cheats

    private bool _cheats;
    public bool Cheats
    {
        get => _cheats;
        set
        {
            if (!Multiplayer.IsServer())
            {
                Print("The client does not have the authority to set this value");
                GD.PrintErr("Cannot set Cheats on client");
                return;
            }
            
            if (value)
                Lobby.Log($"Cheats enabled by {Lobby.LocalPlayerInfo.PlayerName}");
            
            Rpc(MethodName.SendCheatsRequest, value);
        }
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable, CallLocal = true)]
    private void SendCheatsRequest(bool cheats)
    {
        _cheats = cheats;
    }

    private double GetTimeScale() => Engine.TimeScale;

    private void SetTimeScale(double timeScale)
    {
        if (!Multiplayer.IsServer())
        {
            GD.PrintErr("Cannot set TimeScale on client");
            return;
        }
        
        Rpc(MethodName.RpcTimeScale, timeScale);
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Reliable, CallLocal = true)]
    private void RpcTimeScale(double timeScale)
    {
        Engine.TimeScale = timeScale;
    }

    #endregion

    #endregion

    public void EnterCommand(string command)
    {
        if (string.IsNullOrEmpty(command))
            return;

        command = command.Replace("[", "[lb]");
        
        Print($">>> {command}");
        
        string[] split = GetRawCmdArgs(command);
        if (split.Length == 0)
            return;
        
        string commandName = split[0].Trim();
        if (!HasCommand(commandName))
        {
            Print($"Command {commandName} not found");
            return;
        }

        Array<Variant> args = ProcessCmdArgs(split);
        
        if (args.Count < Commands[commandName].GetRequiredArgumentCount())
        {
            PrintError($"{commandName} requires {Commands[commandName].GetRequiredArgumentCount()} arguments, only {args.Count} are provided");
            PrintInfo("Use [color=sky_blue]helpS(string commandName)[/color] for info on how to use a command");
            return;
        }
        
        Commands[commandName].Trigger(args);
    }

    public Variant ReturnCommand(string command)
    {
        if (string.IsNullOrEmpty(command))
            return default;
        
        Print($">>> {command}");
        
        string[] split = GetRawCmdArgs(command);
        if (split.Length == 0)
            return default;
        
        string commandName = split[0].Trim();
        if (!HasCommand(commandName))
        {
            Print($"Command {commandName} not found");
            return default;
        }
        
        return Commands[commandName].GetReturnValue(ProcessCmdArgs(split));
    }

    public string[] GetRawCmdArgs(string command)
    {
        return command.SanitizedSplit(' ', 16);
    }

    public Array<Variant> ProcessCmdArgs(string[] split)
    {
        Array<Variant> args = new Array<Variant>();
        for (int i = 1; i < split.Length; i++)
        {
            string arg = split[i].Trim();
            if (arg.StartsWith('"') && arg.EndsWith('"'))
                args.Add(arg.Trim('"'));
            else if (arg.StartsWith('$') && arg.EndsWith('"')) // string concat
            {
                args.Add(ReturnCommand(arg.Trim('"', '$')));
            }
            else if (arg.EndsWith('u')) // unsigned 64bit integer
            {
                args.Add(ulong.Parse(arg.Trim('u')));
            }
            else
            {
                args.Add(GD.StrToVar(arg));
            }
        }
        
        return args;
    }

    public static void TriggerCommand(StringName commandName, params Variant[] args)
    {
        if (Instance == null)
            return;
        
        if (!Commands.ContainsKey(commandName))
            return;
        
        Commands[commandName].Trigger(new Array<Variant>(args));
    }
}