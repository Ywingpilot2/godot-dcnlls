using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Scenes;

[GlobalClass]
[Tool]
public partial class SceneInstantiatorEntity : BaseEntity
{
    [Export] public bool AllowSelf { get; set; } = true;
    [Export] public string ChildOf { get; set; } = "";
    [Export(PropertyHint.FilePath, "*.tscn")] public string ScenePath { get; set; } = "Res://";
    [Export] public bool IsMetaProperty { get; set; } = false;
    [Export] public StringName TemplateProperty = "TemplateValue";

    [InputProperty] public Variant TemplateValue;
    [OutputProperty] public Node? Scene;

    [EventInput]
    public async void Instantiate()
    {
        if (!IsInstanceValid(Scene))
            Scene = null;
        
        Scene?.QueueFree();
        PackedScene scene = ResourceLoader.Load<PackedScene>(ScenePath);
        Scene = scene.Instantiate();
        Node? childOf = null;
        if (!string.IsNullOrEmpty(ChildOf))
        {
            childOf = AttachedNode.GetNodeOrNull(ChildOf);
        }

        if (childOf == null)
        {
            if (AllowSelf)
                childOf = AttachedNode;
            else
            {
                Scene.Free();
                return;
            }
        }
        
        childOf.CallDeferred(Node.MethodName.AddChild, Scene);
        if (IsMetaProperty)
            Scene.SetMeta(TemplateProperty, TemplateValue);
        else
            Scene.Set(TemplateProperty, TemplateValue);
        
        if (Scene is Node3D scene3D && scene3D.TopLevel && childOf is Node3D parent3D)
        {
            scene3D.Transform = parent3D.GlobalTransform;
        }
        PushPropertyUpdate(PropertyName.Scene);
    }

    [EventInput]
    public void Sfree()
    {
        Scene?.QueueFree();
        Scene = null;
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.TemplateValue)
        {
            TemplateValue = value;
            if (Scene != null)
            {
                if (IsMetaProperty)
                    Scene.SetMeta(TemplateProperty, TemplateValue);
                else
                    Scene.Set(TemplateProperty, TemplateValue);
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}