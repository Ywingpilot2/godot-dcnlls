using DCNLLS.Networking;
using Godot;

namespace DCNLLS.Logic.Blueprints.Connections;

[GlobalClass]
[Tool]
public partial class BaseConnection : Resource
{
    [Export] public Realm Realm { get; set; }
    [Export] public uint SourceId { get; set; }
    [Export] public uint TargetId { get; set; }

    [Export]
    public string SourceName
    {
        get;
        set
        {
            field = value;
            SourceHash = GD.Hash(field);
        }
    } = "";
    public int SourceHash { get; private set; }

    [Export]
    public string TargetName
    {
        get;
        set
        {
            field = value;
            TargetHash = GD.Hash(field);
        }
    } = "";
    public int TargetHash { get; private set; }

    public override string ToString()
    {
        return $"{SourceId} ({SourceName}) -> {TargetId} ({TargetName})";
    }
}