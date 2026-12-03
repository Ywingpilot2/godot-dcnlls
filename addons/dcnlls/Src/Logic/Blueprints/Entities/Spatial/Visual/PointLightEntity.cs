using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial.Visual;

[GlobalClass]
[Tool]
public partial class PointLightEntity : DynamicLightEntity
{
    [ExportGroup("Omni")]
    [Export(PropertyHint.Range, "0,4096,0.001,or_greater,exp,suffix:m")]
    public float Range
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.Range, value);

            field = value;
        }
    } = 5;

    [Export(PropertyHint.Range, "-10,10,0.001,or_greater,or_less")]
    public float Attenuation
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.Attenuation, value);

            field = value;
        }
    } = 1;
    
    [Export]
    public RenderingServer.LightOmniShadowMode ShadowMode
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightOmniSetShadowMode(LightRid, ShadowMode);
        }
    }

    public override void _Enter()
    {
        base._Enter();
        Range = Range;
        Attenuation = Attenuation;
        ShadowMode = ShadowMode;
    }

    protected override Rid CreateLight()
    {
        return RenderingServer.OmniLightCreate();
    }
}