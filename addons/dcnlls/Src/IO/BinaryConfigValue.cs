using Godot;

namespace DCNLLS.IO;

[Tool]
public partial class BinaryConfigValue : RefCounted
{
    public string Name { get; set; } = "Value";
    public Variant Value { get; set; }
}