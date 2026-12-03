using H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;
using Zomp.EFCore.WindowFunctions;
using Zomp.EFCore.WindowFunctions.Infrastructure.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Infrastructure.Internal;

/// <summary>
/// Extensions for DbContextOptions.
/// </summary>
public class H2WindowFunctionsDbContextOptionsExtension : IDbContextOptionsExtension
{
    private ExtensionInfo? _info;

    /// <inheritdoc/>
    public DbContextOptionsExtensionInfo Info => _info ??= new ExtensionInfo(this);

    /// <inheritdoc/>
    public void ApplyServices(IServiceCollection services)
    {
        // The plugin of H2 comes before the upstream's one, so that the average of H2 is the one
        // that is asked. The upstream's plugin is not registered at all: the plugin of H2 carries
        // the upstream's translator with it.
        _ = new EntityFrameworkRelationalServicesBuilder(services)
            .TryAdd<IMethodCallTranslatorPlugin, H2WindowFunctionsTranslatorPlugin>();
        services.AddWindowedFunctionsExtension();
    }

    /// <inheritdoc/>
    public void Validate(IDbContextOptions options)
    {
    }

    private sealed class ExtensionInfo(IDbContextOptionsExtension extension) : Zomp.EFCore.WindowFunctions.Infrastructure.Internal.ExtensionInfo(extension)
    {
        public override IDbContextOptionsExtension Extension
            => (H2WindowFunctionsDbContextOptionsExtension)base.Extension;
    }
}
