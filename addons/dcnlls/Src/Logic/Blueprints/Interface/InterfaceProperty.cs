using System;
using DCNLLS.Editor;
using Godot;

namespace DCNLLS.Logic.Blueprints.Interface;

[GlobalClass]
[Tool]
[Obsolete("Use InterfaceItem instead")]
public partial class InterfaceProperty : InterfaceItem
{
    public override ConnectionKind Kind
    {
        get => ConnectionKind.Event;
        set
        {
        }
    }
}