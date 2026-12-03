using Godot;
using DCNLLS.Logic.Blueprints.Transient;

namespace DCNLLS.Editor;

[Tool]
public partial class CommentNode : GraphFrame
{
    public uint Identifier = GD.Randi();
    public CommentNodeTransientData? TransientData;

    public override void _Ready()
    {
        if (TransientData != null)
        {
            PositionOffset = TransientData.PositionOffset;
            Size = TransientData.Size;
            Identifier = TransientData.Identifier;
            Resizable = true;
        }
    }

    public override void _Process(double delta)
    {
        if (TransientData == null)
            return;

        Title = TransientData.CommentText;
        TintColor = TransientData.CommentColor;
    }

    public void SaveData()
    {
        if (TransientData == null)
            return;
        
        TransientData.PositionOffset = PositionOffset;
        TransientData.Size = Size;
    }
}
