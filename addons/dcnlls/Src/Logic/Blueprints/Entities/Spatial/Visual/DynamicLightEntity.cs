using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial.Visual;

[GlobalClass]
[Tool]
public abstract partial class DynamicLightEntity : VisualInstanceEntity
{
    [ExportGroup("Light")]
    [Export] public Color Color {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetColor(LightRid, value);

            field = value;
        }
    } = Colors.White;

    [Export(PropertyHint.Range, "0,16,or_greater")]
    public float Energy
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.Energy, value);

            field = value;
        }
    } = 1;
    [Export(PropertyHint.Range, "0,16,or_greater")] public float IndirectEnergy
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.IndirectEnergy, value);

            field = value;
        }
    } = 1;
    [Export(PropertyHint.Range, "0,16,or_greater")] public float VolumetricFogEnergy
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.Energy, value);

            field = value;
        }
    } = 1;
    [Export] public Texture2D? Projector
    {
        get;
        set
        {
            if (LightRid.IsValid)
            {
                if (value != null)
                    RenderingServer.LightSetProjector(LightRid, value.GetRid());
                else
                    RenderingServer.LightSetProjector(LightRid, default);
            }

            field = value;
        }
    }
    [Export(PropertyHint.Range, "0,16,or_greater")] public float Size 
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.Size, value);

            field = value;
        }
    } = 0;
    [Export(PropertyHint.Range, "0,16,or_greater")] public float Specular 
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.Specular, value);

            field = value;
        }
    } = 0.5f;

    [ExportGroup("Shadow")]
    [Export]
    public bool ShadowEnabled
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetShadow(LightRid, value);
            
            field = value;
        }
    }
    [Export(PropertyHint.Range, "0,10,or_greater")] public float Bias 
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.ShadowBias, value);

            field = value;
        }
    } = 0.1f;
    [Export(PropertyHint.Range, "0,10,or_greater")] public float NormalBias 
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.ShadowNormalBias, value);

            field = value;
        }
    } = 1f;
    [Export(PropertyHint.Range, "0,10,or_greater")] public float TransmittanceBias 
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.TransmittanceBias, value);

            field = value;
        }
    } = 1f;
    [Export] public bool ReverseCullFace 
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetReverseCullFaceMode(LightRid, value);

            field = value;
        }
    }
    [Export(PropertyHint.Range, "0,1")] public float Opacity 
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.ShadowOpacity, value);

            field = value;
        }
    } = 1;
    [Export(PropertyHint.Range, "0,10,or_greater")] public float Blur 
    {
        get;
        set
        {
            if (LightRid.IsValid)
                RenderingServer.LightSetParam(LightRid, RenderingServer.LightParam.ShadowBlur, value);

            field = value;
        }
    } = 1;
    
    protected Rid LightRid;

    public override void _Enter()
    {
        base._Enter();
        LightRid = CreateLight();
        InstanceSetBase(LightRid);
        
        RenderingServer.LightSetBakeMode(LightRid, RenderingServer.LightBakeMode.Dynamic);
        
        // TODO: cleaner way to do all this
        Color = Color;
        Energy = Energy;
        IndirectEnergy = IndirectEnergy;
        VolumetricFogEnergy = VolumetricFogEnergy;
        Projector = Projector;
        Size = Size;
        Specular = Specular;
        Bias = Bias;
        NormalBias = NormalBias;
        TransmittanceBias = TransmittanceBias;
        ReverseCullFace = ReverseCullFace;
        Opacity = Opacity;
        Blur = Blur;
        
        ShadowEnabled = ShadowEnabled;
        Bias = Bias;
        NormalBias = NormalBias;
        TransmittanceBias = TransmittanceBias;
        ReverseCullFace = ReverseCullFace;
        Opacity = Opacity;
        Blur = Blur;
    }

    protected abstract Rid CreateLight();

    [EventInput]
    public void Show()
    {
        Visible = true;
    }
    
    [EventInput]
    public void Hide()
    {
        Visible = false;
    }
}