namespace UWUVCI.Application.Ports
{
    public interface IInjectionConfigReader
    {
        bool DS_Layout { get; }
        bool ST_Layout { get; }
        int Brightness { get; }
        int PixelArtUpscaler { get; }
    }
}
