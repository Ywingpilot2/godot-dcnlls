using DCNLLS.Editor;
using DCNLLS.Logic.Blueprints.Transient;
using DCNLLS.Networking;
using Godot;

namespace DCNLLS.Logic.Blueprints.Interface;

[GlobalClass]
[Tool]
public partial class InterfaceItem : Resource
{
    // TODO: Convert this to string
    [Export]
    public StringName InterfaceName
    {
        get;
        set
        {
            field = value;
            EmitChanged();
        }
    } = "Input";

    [Export]
    public virtual ConnectionKind Kind
    {
        get;
        set
        {
            field = value;
            EmitChanged();
        }
    } = ConnectionKind.Property;

    [Export]
    public PortDirection Direction
    {
        get;
        set
        {
            field = value;
            EmitChanged();
        }
    }
    
    public Variant Value { get; internal set; }
    [Export] public Variant DefaultValue { get; set; }
    
#if TOOLS
    [Export] public TransientNodeData TransientData { get; set; }
    [Export] public Realm ExpectedRealm { get; set; }
#endif

    public InterfaceItem()
    {
#if TOOLS
        TransientData = new TransientNodeData();
#endif
    }

    public InterfaceItem(StringName interfaceName, ConnectionKind interfaceKind, PortDirection direction) : this()
    {
        InterfaceName = interfaceName;
        Kind = interfaceKind;
        Direction = direction;
    }
}