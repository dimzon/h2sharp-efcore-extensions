using H2Sharp.EntityFrameworkCore.Infrastructure.Internal;
using H2Sharp.EntityFrameworkCore.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// The WindowFunctionsH2QueryableMethodTranslatingExpressionVisitorFactory.
/// </summary>
public class WindowFunctionsH2QueryableMethodTranslatingExpressionVisitorFactory : H2QueryableMethodTranslatingExpressionVisitorFactory
{
    private readonly IH2SingletonOptions _h2SingletonOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2QueryableMethodTranslatingExpressionVisitorFactory"/> class.
    /// </summary>
    /// <param name="dependencies">Type mapping source dependencies.</param>
    /// <param name="relationalDependencies">Relational type mapping source dependencies.</param>
    /// <param name="h2SingletonOptions">H2 Singleton Options.</param>
    public WindowFunctionsH2QueryableMethodTranslatingExpressionVisitorFactory(
        QueryableMethodTranslatingExpressionVisitorDependencies dependencies,
        RelationalQueryableMethodTranslatingExpressionVisitorDependencies relationalDependencies,
        IH2SingletonOptions h2SingletonOptions)
        : base(dependencies, relationalDependencies, h2SingletonOptions)
    {
        _h2SingletonOptions = h2SingletonOptions;
    }

    /// <inheritdoc/>
    public override QueryableMethodTranslatingExpressionVisitor Create(QueryCompilationContext queryCompilationContext)
        => new WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor(
            Dependencies,
            RelationalDependencies,
            (RelationalQueryCompilationContext)queryCompilationContext,
            _h2SingletonOptions);
}
