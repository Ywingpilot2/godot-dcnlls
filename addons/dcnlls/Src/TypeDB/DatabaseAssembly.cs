using DCNLLS.Collections;

namespace DCNLLS.TypeDB;

public record DatabaseAssembly(string Name)
{
    public readonly NativeDictionary<string, DatabaseType> Types = new NativeDictionary<string, DatabaseType>();
    public readonly NativeDictionary<string, DatabaseType> TypesByPath = new NativeDictionary<string, DatabaseType>();

    public void AddType(DatabaseType type)
    {
        Types[type.TypeName] = type;
        if (!string.IsNullOrEmpty(type.ScriptPath))
            TypesByPath[type.ScriptPath] = type;
    }
}