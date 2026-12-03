namespace DCNLLS.Editor;

public enum PortDirection
{
    In = 0,
    Out = 1,
}

public static class PortDirectionExtensions
{
    public static PortDirection Opposite(this PortDirection direction)
    {
        if (direction == PortDirection.In)
            return PortDirection.Out;
        
        return PortDirection.In;
    }
}