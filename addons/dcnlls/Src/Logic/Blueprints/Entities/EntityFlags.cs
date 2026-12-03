using System;

namespace DCNLLS.Logic.Blueprints.Entities;

[Flags]
public enum EntityFlags
{
    None = 0,
    ClientEvent = 0b1,
    ServerEvent = 0b10,
    ClientProperty = 0b100,
    ServerProperty = 0b1000,
    EventSubthread = 0b10000,
    PropertySubthread = 0b100000,
}