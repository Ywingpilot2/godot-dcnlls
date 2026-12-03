using Godot;
using Godot.Collections;
using FileAccess = Godot.FileAccess;

namespace DCNLLS.IO;

[Tool]
public partial class BinaryConfig : RefCounted
{
    public string Name { get; set; } = "";
    
    private Dictionary<string, BinaryConfigValue> _valuesCache = new Dictionary<string, BinaryConfigValue>();
    private Array<BinaryConfigValue> _values = new Array<BinaryConfigValue>();

    private Dictionary<string, BinaryConfig> _configsCache = new Dictionary<string, BinaryConfig>();
    private Array<BinaryConfig> _configs = new Array<BinaryConfig>();

    public void AddValue(string key, Variant value)
    {
        _valuesCache[key] = new BinaryConfigValue
        {
            Name = key,
            Value = value
        };
        _values.Add(_valuesCache[key]);
    }

    public void AddConfig(BinaryConfig config)
    {
        _configsCache[config.Name] = config;
        _configs.Add(config);
    }

    public BinaryConfig AddConfig(string name)
    {
        BinaryConfig config = new BinaryConfig();
        config.Name = name;
        AddConfig(config);
        return config;
    }

    public Array<BinaryConfig> GetConfigs()
    {
        return _configs.Duplicate();
    }

    public Array<BinaryConfigValue> GetValues()
    {
        return _values.Duplicate();
    }

    public Variant GetValue(string key)
    {
        if (_valuesCache.TryGetValue(key, out BinaryConfigValue? value))
            return value.Value;
        
        return default;
    }

    public T? GetValue<[MustBeVariant] T>(string key)
    {
        if (_valuesCache.TryGetValue(key, out BinaryConfigValue? value))
            return value.Value.As<T>();
        
        return default;
    }

    public BinaryConfig? GetConfig(string key)
    {
        if (!_configsCache.ContainsKey(key))
            return null;
        
        return _configsCache[key];
    }
    
    public bool HasValue(string key) => _valuesCache.ContainsKey(key);
    public bool HasConfig(string key) => _configsCache.ContainsKey(key);
    
    public void SaveConfig(FileAccess fileAccess)
    {
        fileAccess.StorePascalString(Name);
        
        fileAccess.Store32((uint)_values.Count);
        foreach (BinaryConfigValue value in _values)
        {
            fileAccess.StorePascalString(value.Name);
            fileAccess.StoreVar(value.Value);
        }

        fileAccess.Store32((uint)_configs.Count);
        foreach (BinaryConfig config in _configs)
        {
            config.SaveConfig(fileAccess);
        }
    }

    public void LoadConfig(FileAccess fileAccess)
    {
        Name = fileAccess.GetPascalString();
        uint length = fileAccess.Get32();
        for (int i = 0; i < length; i++)
        {
            AddValue(fileAccess.GetPascalString(), fileAccess.GetVar());
        }

        length = fileAccess.Get32();
        for (int i = 0; i < length; i++)
        {
            BinaryConfig config = new BinaryConfig();
            config.LoadConfig(fileAccess);
            AddConfig(config);
        }
    }
}