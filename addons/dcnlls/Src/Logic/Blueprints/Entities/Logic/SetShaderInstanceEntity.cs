using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Logic;

[GlobalClass]
[Tool]
public partial class SetShaderInstanceEntity : BaseEntity
{
    [Export] public StringName ShaderPropertyName { get; set; } = "";
    [InputProperty] public MeshInstance3D? MeshInstance;
    [InputProperty] public Variant Value;

    public void Update()
    {
        MeshInstance3D? meshInstance3D = MeshInstance;
        
        if (meshInstance3D == null)
        {
            if (AttachedNode is MeshInstance3D mesh)
                meshInstance3D = mesh;
            else
                return;
        }
        
        meshInstance3D.SetInstanceShaderParameter(ShaderPropertyName, Value);
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Value)
        {
            Value = value;
            Update();
        }
        else if (property == PropertyName.MeshInstance)
        {
            MeshInstance = value.As<MeshInstance3D>();
            Update();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}