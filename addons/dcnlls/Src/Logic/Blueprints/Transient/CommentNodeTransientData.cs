using Godot;

namespace DCNLLS.Logic.Blueprints.Transient;

[GlobalClass]
[Tool]
public partial class CommentNodeTransientData : Resource
{
    [Export] public Color CommentColor = new Color(0.239f, 0.502f, 0.29f, 0.741f);
    [Export] public string CommentText = "Title";
    [Export] public Vector2 PositionOffset;
    [Export] public Vector2 Size;
    [Export] public uint Identifier;
}