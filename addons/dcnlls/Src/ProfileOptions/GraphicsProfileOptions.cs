using DCNLLS.IO.Attributes;
using Godot;

namespace DCNLLS.ProfileOptions;

[GlobalClass]
public partial class GraphicsProfileOptions : BaseProfileOptions
{
    public override string ProfileName => "Graphics";
    [Serialized] [Export] public int LightingQuality = 2;
    [Serialized] [Export] public int DoFQuality = 2;
    [Serialized] [Export] public int ShadowQuality = 2;
    [Serialized] [Export] public Viewport.Msaa AntiAliasingQuality = Viewport.Msaa.Msaa2X;
    [Serialized] [Export] public int AntiAliasingMethod = 0;
    [Serialized] [Export] public int FsrSharpness = 25;
    [Serialized] [Export] public int ResolutionScale = 100;

    public override void Apply()
    {
        base.Apply();

        Viewport mainViewport = ProfileOptionsManager.Instance.GetViewport();
        Rid viewportRid = mainViewport.GetViewportRid();
        
        switch (LightingQuality)
        {
            case 0:
            {
                RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Low, true, 0.5f, 2, 25, 100);
                RenderingServer.EnvironmentSetSsilQuality(RenderingServer.EnvironmentSsilQuality.VeryLow, true, 0.5f, 2, 25, 100);
                RenderingServer.EnvironmentSetVolumetricFogFilterActive(false);
                RenderingServer.EnvironmentSetVolumetricFogVolumeSize(32, 32);
                RenderingServer.VoxelGISetQuality(RenderingServer.VoxelGIQuality.Low);
                RenderingServer.GISetUseHalfResolution(true);
            } break;
            case 2:
            {
                RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.High, false, 0.5f, 2, 25, 100);
                RenderingServer.EnvironmentSetSsilQuality(RenderingServer.EnvironmentSsilQuality.High, false, 0.5f, 2, 25, 100);
                RenderingServer.EnvironmentSetVolumetricFogFilterActive(true);
                RenderingServer.EnvironmentSetVolumetricFogVolumeSize(128, 128);
                RenderingServer.VoxelGISetQuality(RenderingServer.VoxelGIQuality.High);
                RenderingServer.GISetUseHalfResolution(false);
            } break;
            default:
            {
                RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Medium, true, 0.5f, 2, 25, 100);
                RenderingServer.EnvironmentSetSsilQuality(RenderingServer.EnvironmentSsilQuality.Medium, true, 0.5f, 2, 25, 100);
                RenderingServer.EnvironmentSetVolumetricFogFilterActive(true);
                RenderingServer.EnvironmentSetVolumetricFogVolumeSize(64, 64);
                RenderingServer.VoxelGISetQuality(RenderingServer.VoxelGIQuality.Low);
                RenderingServer.GISetUseHalfResolution(false);
            } break;
        }
        
        switch (DoFQuality)
        {
            case 0:
            {
                RenderingServer.CameraAttributesSetDofBlurQuality(RenderingServer.DofBlurQuality.Low, false);
                RenderingServer.CameraAttributesSetDofBlurBokehShape(RenderingServer.DofBokehShape.Hexagon);
            } break;
            case 2:
            {
                RenderingServer.CameraAttributesSetDofBlurQuality(RenderingServer.DofBlurQuality.High, true);
                RenderingServer.CameraAttributesSetDofBlurBokehShape(RenderingServer.DofBokehShape.Circle);
            } break;
            default:
            {
                RenderingServer.CameraAttributesSetDofBlurQuality(RenderingServer.DofBlurQuality.Medium, false);
                RenderingServer.CameraAttributesSetDofBlurBokehShape(RenderingServer.DofBokehShape.Circle);
            } break;
        }
        
        switch (ShadowQuality)
        {
            case 0:
            {
                RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftVeryLow);
                RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftVeryLow);
                    
                RenderingServer.DirectionalShadowAtlasSetSize(2048, true);
                RenderingServer.ViewportSetPositionalShadowAtlasSize(viewportRid, 2048, true);
            } break;
            case 2:
            {
                RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftUltra);
                RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftUltra);
                    
                RenderingServer.DirectionalShadowAtlasSetSize(8192, false);
                RenderingServer.ViewportSetPositionalShadowAtlasSize(viewportRid, 4096);
            } break;
            default:
            {
                RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium);
                RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftHigh);
                    
                RenderingServer.DirectionalShadowAtlasSetSize(2048, false);
                RenderingServer.ViewportSetPositionalShadowAtlasSize(viewportRid, 2048);
            } break;
        }

        mainViewport.Msaa3D = AntiAliasingQuality;
        mainViewport.Msaa2D = AntiAliasingQuality;

        mainViewport.FsrSharpness = (FsrSharpness * 2) / 100f;

        Viewport.ScreenSpaceAAEnum defaultAA = Viewport.ScreenSpaceAAEnum.Disabled;
        if (AntiAliasingQuality != Viewport.Msaa.Disabled)
        {
            defaultAA = Viewport.ScreenSpaceAAEnum.Smaa;
        }
        
        switch (AntiAliasingMethod)
        {
            case 0:
            {
                mainViewport.UseTaa = false;
                mainViewport.ScreenSpaceAA = defaultAA;
                mainViewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
            } break;
            case 1:
            {
                mainViewport.UseTaa = false;
                mainViewport.ScreenSpaceAA = defaultAA;
                mainViewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr2;
            } break;
            case 2:
            {
                mainViewport.UseTaa = false;
                mainViewport.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
                mainViewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
            } break;
            case 3:
            {
                mainViewport.UseTaa = true;
                mainViewport.ScreenSpaceAA = defaultAA;
                mainViewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
            } break;
        }
    }
}