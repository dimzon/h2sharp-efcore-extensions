#pragma warning disable IDE0130 // Namespace does not match folder structure
using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions.Infrastructure.Internal;
using H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions;
#pragma warning restore IDE0130 // Namespace does not match folder structure

/// <summary>
/// Window function extension methods for <see cref="H2DbContextOptionsBuilder"/>.
/// </summary>
public static class H2WindowFunctionsDbContextOptionsBuilderExtensions
{
    /// <summary>
    /// Use window functions.
    /// </summary>
    /// <param name="builder">The builder being used to configure H2.</param>
    /// <returns>The same builder so that further configuration can be chained.</returns>
    public static H2DbContextOptionsBuilder UseWindowFunctions(
        this H2DbContextOptionsBuilder builder) => builder.AddOrUpdateExtension();

    private static H2DbContextOptionsBuilder AddOrUpdateExtension(
        this H2DbContextOptionsBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var coreOptionsBuilder = ((IRelationalDbContextOptionsBuilderInfrastructure)builder).OptionsBuilder;
        var extension = coreOptionsBuilder.Options.FindExtension<H2WindowFunctionsDbContextOptionsExtension>()
            ?? new H2WindowFunctionsDbContextOptionsExtension();

        ((IDbContextOptionsBuilderInfrastructure)coreOptionsBuilder).AddOrUpdateExtension(extension);
        _ = coreOptionsBuilder.ReplaceService<IRelationalParameterBasedSqlProcessorFactory, WindowFunctionsH2ParameterBasedSqlProcessorFactory>();
        _ = coreOptionsBuilder.ReplaceService<IQuerySqlGeneratorFactory, WindowFunctionsH2QuerySqlGeneratorFactory>();
        _ = coreOptionsBuilder.ReplaceService<IEvaluatableExpressionFilter, WindowFunctionsH2EvaluatableExpressionFilter>();
        _ = coreOptionsBuilder.ReplaceService<IQueryableMethodTranslatingExpressionVisitorFactory, WindowFunctionsH2QueryableMethodTranslatingExpressionVisitorFactory>();
        _ = coreOptionsBuilder.ReplaceService<IQueryTranslationPreprocessorFactory, WindowFunctionsRelationalQueryTranslationPreprocessorFactory>();

        return builder;
    }
}
