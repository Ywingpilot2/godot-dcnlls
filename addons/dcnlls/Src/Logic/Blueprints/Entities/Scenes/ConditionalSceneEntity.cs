using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Scenes;

[GlobalClass]
[Tool]
public partial class ConditionalSceneEntity : SceneInstantiatorEntity
{
    [InputProperty] public bool Condition;
    
    public override Array<StringName> GetInputEvents()
    {
        return [];
    }

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.Condition)
        {
            Condition = value.As<bool>();
            if (Condition && Scene == null)
            {
                Instantiate();
            }
            else if (!Condition)
            {
                Sfree();
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }
}