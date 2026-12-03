using DCNLLS.IO;
using Godot;

namespace DCNLLS.ProfileOptions;

[GlobalClass]
public abstract partial class BaseProfileOptions : Resource, IConfigSerializable
{
    public abstract string ProfileName { get; }
    
    public virtual void Setup()
    {
        
    }

    public virtual void Apply()
    {
        
    }
}