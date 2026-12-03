using Zomp.EFCore.BinaryFunctions;

namespace H2Sharp.EntityFrameworkCore.BinaryFunctions.Infrastructure.Internal;

/// <summary>
/// Extensions for DbContextOptions.
/// </summary>
public class H2BinaryFunctionsDbContextOptionsExtension : IDbContextOptionsExtension
{
    private ExtensionInfo? _info;

    /// <inheritdoc/>
    public DbContextOptionsExtensionInfo Info => _info ??= new ExtensionInfo(this);

    /// <inheritdoc/>
    public void ApplyServices(IServiceCollection services) => services.AddBinaryFunctionsExtension();

    /// <inheritdoc/>
    public void Validate(IDbContextOptions options)
    {
    }

    private sealed class ExtensionInfo(IDbContextOptionsExtension extension)
        : Zomp.EFCore.BinaryFunctions.Infrastructure.Internal.ExtensionInfo(extension)
    {
        public override IDbContextOptionsExtension Extension
            => (H2BinaryFunctionsDbContextOptionsExtension)base.Extension;
    }
}
