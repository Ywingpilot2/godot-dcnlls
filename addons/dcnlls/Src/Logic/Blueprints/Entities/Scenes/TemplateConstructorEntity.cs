using System.Linq;
using DCNLLS.Collections;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Scenes;

[GlobalClass]
[Tool]
public partial class TemplateConstructorEntity : BaseEntity
{
    [Export] public bool SelfAsParent { get; set; } = true;
    [Export] public PackedScene TemplateScene { get; set; }
    [Export] public bool MetaProperty { get; set; } = false;
    [Export] public StringName? TemplateProperty;
    [InputProperty] public Node? TemplateParent;
    [InputProperty] public Variant TemplateSource;

    private readonly NativeList<Node> _templates = new NativeList<Node>();

    public override void _Ready()
    {
        if (ValidPushContext())
        {
            Update();
        }
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.TemplateSource)
        {
            TemplateSource = value;
            Update();
        }
        else if (property == PropertyName.TemplateParent)
        {
            TemplateParent = value.As<Node>();
            Update();
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    private void Update()
    {
        Node? parent = null;
        if (TemplateParent == null && SelfAsParent)
        {
            parent = AttachedNode;
        }
        else
        {
            parent = TemplateParent;
        }
        
        if (parent == null)
            return;

        foreach (Node node in _templates.ToList())
        {
            parent.RemoveChild(node);
            node.QueueFree();
        }
        
        _templates.Clear();

        void ConstructTemplate(Variant value)
        {
            Node node = TemplateScene.Instantiate();
            if (TemplateProperty != null)
            {
                if (MetaProperty)
                    node.SetMeta(TemplateProperty, value);
                else
                    node.Set(TemplateProperty, value);
            }
            
            parent.AddChild(node);
            _templates.Add(node);
        }
        
        switch (TemplateSource.VariantType)
        {
            case Variant.Type.PackedVector4Array:
            case Variant.Type.PackedVector3Array:
            case Variant.Type.PackedVector2Array:
            case Variant.Type.PackedStringArray:
            case Variant.Type.PackedInt64Array:
            case Variant.Type.PackedInt32Array:
            case Variant.Type.PackedFloat64Array:
            case Variant.Type.PackedFloat32Array:
            case Variant.Type.PackedColorArray:
            case Variant.Type.PackedByteArray:
            case Variant.Type.Array:
            {
                Array array = TemplateSource.AsGodotArray();
                foreach (Variant variant in array)
                {
                    ConstructTemplate(variant);
                }
            } break;
            case Variant.Type.Nil:
            {
            } break;
            default:
            {
                ConstructTemplate(TemplateSource);
            } break;
        }
    }
}