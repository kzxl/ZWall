using ZWall.Models;

namespace ZWall.Providers;

public interface IImageProviderFactory
{
    IImageProvider CreateProvider(ProviderConfig config);
}
