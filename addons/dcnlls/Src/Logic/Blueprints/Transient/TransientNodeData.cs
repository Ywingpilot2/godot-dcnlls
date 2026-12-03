
using Godot;

namespace DCNLLS.Logic.Blueprints.Transient;

[GlobalClass]
[Tool]
public partial class TransientNodeData : Resource
{
#if TOOLS
    [Export] public Vector2 Position { get; set; }
    [Export] public float Zoom { get; set; } = 1;
#endif
}