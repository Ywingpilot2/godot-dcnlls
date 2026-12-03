using System.IO;
using DCNLLS.Extensions;
using DCNLLS.IO;
using DCNLLS.IO.Attributes;
using Environment = System.Environment;
using Godot;
using Godot.Collections;
using FileAccess = Godot.FileAccess;

namespace DCNLLS.ProfileOptions;

public partial class ProfileOptionDatabase : Resource
{
    private static readonly string SettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "My Games", ProjectSettings.GetSetting("application/config/name").AsString()) + "/";

    [Signal]
    public delegate void ProfileOptionsAppliedEventHandler();
    
    [Serialized] [Export] public Array<BaseProfileOptions> Settings = new Array<BaseProfileOptions>();

    public void Initialize()
    {
        foreach (BaseProfileOptions setting in Settings)
        {
            setting.Setup();
        }
        
        Load();
        foreach (BaseProfileOptions setting in Settings)
        {
            setting.Apply();
        }
        
        EmitSignalProfileOptionsApplied();
    }

    public void Load()
    {
        if (!File.Exists($"{SettingsPath}/settings/ProfileOptions"))
        {
            // Save our default settings then load everything
            Save();
        }
        
        FileAccess fileAccess = FileAccess.Open($"{SettingsPath}settings/ProfileOptions", FileAccess.ModeFlags.Read);
        BinaryConfig config = new BinaryConfig();
        config.LoadConfig(fileAccess);

        foreach (BaseProfileOptions setting in Settings)
        {
            BinaryConfig? settingConfig = config.GetConfig(setting.ProfileName);
            if (settingConfig == null)
                continue;
            
            setting.Load(settingConfig);
        }
        
        fileAccess.Close();
    }

    public void Save()
    {
        if (!Directory.Exists($"{SettingsPath}/settings"))
            Directory.CreateDirectory($"{SettingsPath}/settings");
        
        FileAccess fileAccess = FileAccess.Open($"{SettingsPath}settings/ProfileOptions", FileAccess.ModeFlags.Write);
        if (fileAccess == null)
        {
            GD.PushError($"Unable to create settings file: {FileAccess.GetOpenError()}");
            throw new IOException($"Unable to create settings file: {FileAccess.GetOpenError()}");
        }

        BinaryConfig root = new BinaryConfig()
        {
            Name = "Root"
        };

        foreach (BaseProfileOptions setting in Settings)
        {
            setting.Save(root.AddConfig(setting.ProfileName));
        }
        
        root.SaveConfig(fileAccess);
        fileAccess.Flush();
    }

    public void ApplySettings()
    {
        foreach (BaseProfileOptions setting in Settings)
        {
            setting.Apply();
        }
        
        EmitSignalProfileOptionsApplied();
    }

    public BaseProfileOptions? GetOption(string name)
    {
        foreach (BaseProfileOptions setting in Settings)
        {
            if (setting.GetType().Name == name)
                return setting;
        }
        
        return null;
    }
}