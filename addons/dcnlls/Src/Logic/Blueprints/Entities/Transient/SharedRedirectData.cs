#if TOOLS
using DCNLLS.Editor;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Transient;

[GlobalClass]
[Tool]
public partial class SharedRedirectData : Resource
{
    private ConnectionKind _connectionKind;

    [Export]
    public ConnectionKind ConnectionKind
    {
        get => _connectionKind;
        set
        {
            _connectionKind = value;
            EmitChanged();
        }
    }
}
#endif