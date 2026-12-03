using DCNLLS.Developer;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Developer;

[GlobalClass]
[Tool]
public partial class PrinterEntity : BaseEntity
{
    [InputProperty] [Export] public string Message = "";

    [EventInput]
    public void Print()
    {
#if TOOLS
        if (Engine.IsEditorHint())
        {
            GD.Print(Message);
            return;
        }
#endif
        
        DeveloperConsole.Print(Message);
    }

#if TOOLS
    public override string GetSubHeader()
    {
        return Message;
    }
#endif
}