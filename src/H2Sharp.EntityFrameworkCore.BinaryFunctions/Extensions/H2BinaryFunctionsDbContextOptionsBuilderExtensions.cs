#pragma warning disable IDE0130 // Namespace does not match folder structure
using H2Sharp.EntityFrameworkCore.BinaryFunctions.Infrastructure.Internal;
using H2Sharp.EntityFrameworkCore.BinaryFunctions.Query.Internal;
using H2Sharp.EntityFrameworkCore.BinaryFunctions.Storage.Internal;
using H2Sharp.EntityFrameworkCore.Infrastructure;
using Zomp.EFCore.BinaryFunctions.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.BinaryFunctions;
#pragma warning restore IDE0130 // Namespace does not match folder structure

/// <summary>
/// Binary function extension methods for <see cref="H2DbContextOptionsBuilder"/>.
/// </summary>
public static class H2BinaryFunctionsDbContextOptionsBuilderExtensions
{
    /// <summary>
    /// Use the binary functions.
    /// </summary>
    /// <param name="builder">The builder being used to configure H2.</param>
    /// <returns>The same builder so that further configuration can be chained.</returns>
    public static H2DbContextOptionsBuilder UseBinaryFunctions(
        this H2DbContextOptionsBuilder builder) => builder.AddOrUpdateExtension();

    private static H2DbContextOptionsBuilder AddOrUpdateExtension(
        this H2DbContextOptionsBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var coreOptionsBuilder = ((IRelationalDbContextOptionsBuilderInfrastructure)builder).OptionsBuilder;
        var extension = coreOptionsBuilder.Options.FindExtension<H2BinaryFunctionsDbContextOptionsExtension>()
            ?? new H2BinaryFunctionsDbContextOptionsExtension();

        ((IDbContextOptionsBuilderInfrastructure)coreOptionsBuilder).AddOrUpdateExtension(extension);
        _ = coreOptionsBuilder.ReplaceService<IRelationalTypeMappingSource, BinaryH2TypeMappingSource>();
        _ = coreOptionsBuilder.ReplaceService<IQuerySqlGeneratorFactory, BinaryH2QuerySqlGeneratorFactory>();
        _ = coreOptionsBuilder.ReplaceService<IBinaryTranslatorPluginFactory, H2BinaryTranslatorPluginFactory>();

        return builder;
    }
}
