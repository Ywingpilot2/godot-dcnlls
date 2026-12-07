using System;
using System.Diagnostics;
using System.Reflection;
using DCNLLS.Developer;
using Godot;

namespace DCNLLS.ProfileOptions;

/// <summary>
/// Handles getting and setting of <see cref="BaseProfileOptions"/>. Profile options are used to allow the player and developer to save user data such as graphical options, username preference, and other settings.
/// </summary>
[GlobalClass]
public partial class ProfileOptionsManager : Node
{
    public const string SETTINGS_PATH = "addons/dcnlls/profiles";
    public const string PROFILE_OPTION_DATABASE_PATH = $"{SETTINGS_PATH}/database";
    
    public static ProfileOptionsManager Instance { get; private set; }
    public ProfileOptionDatabase Database { get; private set; }

    public override void _Ready()
    {
        Instance = this;
        string dbPath = ProjectSettings.GetSetting(PROFILE_OPTION_DATABASE_PATH).AsString();
        if (ResourceLoader.Exists(dbPath))
        {
            Database = ResourceLoader.Load<ProfileOptionDatabase>(dbPath);
        }
        else
        {
            Database = new ProfileOptionDatabase();
        }
        
        DeveloperConsole.RegisterCommand(Callable.From<string, StringName, Variant>(SetProfileOption), this);
        DeveloperConsole.RegisterCommand(Callable.From<string, StringName>(_GetProfileOptionCommand), this);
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

    /// <summary>
    /// Sets a profile option
    /// </summary>
    /// <param name="name">The name of the <see cref="BaseProfileOptions"/> that has the option property</param>
    /// <param name="option">The name of the property to set on the <see cref="BaseProfileOptions"/></param>
    /// <param name="value">The value to set the option to</param>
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
    
    private void _GetProfileOptionCommand(string name, StringName option)
    {
        BaseProfileOptions? options = Database.GetOption(name);
        if (options == null)
        {
            DeveloperConsole.Print($"Option container {name} not found");
            return;
        }
        
        DeveloperConsole.Print($"Option container {name}: {options.Get(option)}");
    }

    /// <summary>
    /// Gets the value of a profile option, formatted as <code>BaseProfileOptions.Property</code>
    /// </summary>
    /// <returns>Nil if no <see cref="BaseProfileOptions"/> of that name was found, otherwise the value of the profile option</returns>
    public static Variant GetVar(string varName)
    {
        string[] split = varName.Split('.');
        Debug.Assert(split.Length == 2, "split.Length == 2", detailMessage:$"GetVar failed due to varName being improperly formatted: {varName}");
        
        BaseProfileOptions? options = Instance.Database.GetOption(split[0].Trim());
        if (options == null)
            return default;

        return options.Get(split[1].Trim());
    }

    /// <summary>
    /// Simplified version of <see cref="SetProfileOption"/> which has the name and property unified as one string
    /// </summary>
    /// <param name="varName">where to get the value from, formatted as <code>BaseProfileOptions.Property</code></param>
    /// <param name="value">The value to set the option to</param>
    public static void SetVar(string varName, Variant value)
    {
        string[] split = varName.Split('.');
        Debug.Assert(split.Length == 2, "split.Length == 2");
        
        BaseProfileOptions? options = Instance.Database.GetOption(split[0].Trim());
        Debug.Assert(options != null, "options != null", "specified option was not found");

        options.Set(split[1].Trim(), value);
    }

    /// <summary>
    /// Gets a <see cref="BaseProfileOptions"/>
    /// </summary>
    /// <param name="option">The name of the option to get. If left as null, will be the type of <see cref="T"/></param>
    /// <typeparam name="T">The type to expect</typeparam>
    /// <returns>Null if it does not exist or does not match the expected type, otherwise the <see cref="BaseProfileOptions"/> with matching name and type.</returns>
    public static T? GetOptions<T>(string? option = null) where T : BaseProfileOptions
    {
        if (option == null)
        {
            option = typeof(T).Name;
        }
        
        T? options = Instance.Database.GetOption(option) as T;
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