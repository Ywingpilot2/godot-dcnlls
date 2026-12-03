#if TOOLS
using Godot;

namespace DCNLLS.Editor;

[Tool]
public partial class PortInfo : Resource
{
    public StringName Name = "";
    public ConnectionKind Kind;
    public string PortType;
    public uint PortOwner;
    
    public PortDirection Direction;
    public int Index;
    public bool IsPortConnected;
    public ulong ConnectedNode;
    public StringName? ConnectedPort;

    public void ConnectToPort(PortInfo portInfo)
    {
        IsPortConnected = true;
        ConnectedNode = portInfo.PortOwner;
        ConnectedPort = portInfo.Name;
    }

    public void DisconnectFromPort()
    {
        IsPortConnected = false;
        ConnectedNode = 0;
        ConnectedPort = null;
    }

    public override bool Equals(object? obj)
    {
        if (obj is not PortInfo p)
            return false;
        
        return Name == p.Name && Direction == p.Direction && PortType == p.PortType && PortOwner == p.PortOwner && Kind == p.Kind;
    }
}
#endif