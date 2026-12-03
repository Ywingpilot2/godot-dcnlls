using System;
using System.Diagnostics;
using System.Reflection;
using DCNLLS.Developer;
using Godot;

namespace DCNLLS.ProfileOptions;

[GlobalClass]
public partial class ProfileOptionsManager : Node
{
    public const string SETTINGS_PATH = "addons/dcnlls/profiles";
    public const string PROFILE_OPTION_DATABASE_PATH = $"{SETTINGS_PATH}/database";
    
    public static ProfileOptionsManager Instance { get; private set; }
    public ProfileOptionDatabase Database { get; private set; } = ResourceLoader.Load<ProfileOptionDatabase>(ProjectSettings.GetSetting(PROFILE_OPTION_DATABASE_PATH).AsString());

    public override void _Ready()
    {
        Instance = this;
        DeveloperConsole.RegisterCommand(Callable.From<string, StringName, Variant>(SetProfileOption), this);
        DeveloperConsole.RegisterCommand(Callable.From<string, StringName>(GetProfileOption), this);
        DeveloperConsole.RegisterCommand(Callable.From(SaveProfileOptions), this);
        foreach (BaseProfileOptions setting in Database.Settings)
        {
            foreach (FieldInfo runtimeField in setting.GetType().GetRuntimeFields())
            {
                Type declaringType = runtimeField.DeclaringType ?? setting.GetType();

                if (runtimeField.GetCustomAttribute<ExportAttribute>() != null)
                {
                    ProfileOptionCommand command = new ProfileOptionCommand()
                    {
                        Name = $"{declaringType.Name}.{runtimeField.Name}",
                        OptionName = runtimeField.Name,
                        Options = setting
                    };
                    
                    DeveloperConsole.RegisterCommand(command);
                }
            }
        }
        
        Database.Initialize();
    }

    public void SetProfileOption(string name, StringName option, Variant value)
    {
        BaseProfileOptions? options = Database.GetOption(name);
        if (options == null)
        {
            DeveloperConsole.Print($"Option container {name} not found");
            return;
        }
        
        options.Set(option, value);
        Database.ApplySettings();
    }
    
    public void GetProfileOption(string name, StringName option)
    {
        BaseProfileOptions? options = Database.GetOption(name);
        if (options == null)
        {
            DeveloperConsole.Print($"Option container {name} not found");
            return;
        }
        
        DeveloperConsole.Print($"Option container {name}: {options.Get(option)}");
    }

    public static Variant GetVar(string varName)
    {
        string[] split = varName.Split('.');
        Debug.Assert(split.Length == 2, "split.Length == 2");
        
        BaseProfileOptions? options = Instance.Database.GetOption(split[0].Trim());
        Debug.Assert(options != null, "options != null", "specified option was not found");

        return options.Get(split[1].Trim());
    }

    public static void SetVar(string varName, Variant value)
    {
        string[] split = varName.Split('.');
        Debug.Assert(split.Length == 2, "split.Length == 2");
        
        BaseProfileOptions? options = Instance.Database.GetOption(split[0].Trim());
        Debug.Assert(options != null, "options != null", "specified option was not found");

        options.Set(split[1].Trim(), value);
    }

    public static T GetOptions<T>(string? option = null) where T : BaseProfileOptions
    {
        if (option == null)
        {
            option = typeof(T).Name;
        }
        
        T? options = Instance.Database.GetOption(option) as T;
        Debug.Assert(options != null, "options != null", "specified option was not found");
        return options;
    }

    public void SaveProfileOptions()
    {
        Database.Save();
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (inputEvent.IsReleased() && inputEvent is InputEventKey eventKey)
        {
            switch (eventKey.Keycode)
            {
                case Key.Enter when eventKey.AltPressed:
                case Key.F11:
                {
                    Window window = GetTree().GetRoot();
                    switch (window.Mode)
                    {
                        case Window.ModeEnum.Windowed:
                        case Window.ModeEnum.Minimized:
                        case Window.ModeEnum.Maximized:
                        {
                            SetProfileOption(nameof(DisplayProfileOptions), "WindowMode", (long)Window.ModeEnum.ExclusiveFullscreen);
                            SaveProfileOptions();
                        } break;
                        case Window.ModeEnum.Fullscreen:
                        case Window.ModeEnum.ExclusiveFullscreen:
                        {
                            SetProfileOption(nameof(DisplayProfileOptions), "WindowMode", (long)Window.ModeEnum.Windowed);
                            SaveProfileOptions();
                        } break;
                    }
                    
                    GetViewport().SetInputAsHandled();
                } break;
            }
        }
    }
}