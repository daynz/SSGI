namespace YZ_SSGI.Scripts.Enums
{
    public enum SsgiPassType
    {
        ThicknessMaskPrePass,
        ThicknessMask,
        SsgiObjects,
        ScreenCapture,
        LightCapture,
        WorldPositions,
        WorldPosDepth,
        Normals,
        NormalsDepth,
        SsgiColor,
        SsgiShadow,
        SsgiLightDir,
        PreDenoised1Color,
        PreDenoised1Shadow,
        PreDenoised1LightDir,
        PreDenoised2Color,
        PreDenoised2Shadow,
        PreDenoised2LightDir,
        FinalDenoisedColor,
        FinalDenoisedShadow,
        FinalDenoisedLightDir,
    }
}