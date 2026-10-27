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
    public void ApplyServices(IServiceCollection services) => services.AddWindowedFunctionsExtension();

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
