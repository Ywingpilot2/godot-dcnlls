using System;

namespace DCNLLS.Logic.Blueprints;

[Flags]
public enum BlueprintFlags
{
    None = 0,
    Networked = 0b1,
    Dynamic = 0b10,
}