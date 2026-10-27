using H2Sharp.EntityFrameworkCore.Infrastructure.Internal;
using H2Sharp.EntityFrameworkCore.Query.Internal;
using Zomp.EFCore.WindowFunctions.Extensions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// The WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor.
/// </summary>
public class WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor : H2QueryableMethodTranslatingExpressionVisitor
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor"/> class.
    /// </summary>
    /// <param name="dependencies">Type mapping source dependencies.</param>
    /// <param name="relationalDependencies">Relational type mapping source dependencies.</param>
    /// <param name="queryCompilationContext">The query compilation context object to use.</param>
    /// <param name="h2SingletonOptions">H2 Singleton Options.</param>
    public WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor(
        QueryableMethodTranslatingExpressionVisitorDependencies dependencies,
        RelationalQueryableMethodTranslatingExpressionVisitorDependencies relationalDependencies,
        RelationalQueryCompilationContext queryCompilationContext,
        IH2SingletonOptions h2SingletonOptions)
        : base(dependencies, relationalDependencies, queryCompilationContext, h2SingletonOptions)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor"/> class.
    /// </summary>
    /// <param name="parentVisitor">The visitor translating the query this subquery belongs to.</param>
    protected WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor(WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor parentVisitor)
        : base(parentVisitor)
    {
    }

    /// <inheritdoc/>
    protected override Expression VisitMethodCall(MethodCallExpression methodCallExpression)
        => SubQueryProcessor.ProcessSubQuery(this, methodCallExpression)
            ?? base.VisitMethodCall(methodCallExpression);

    /// <inheritdoc/>
    protected override QueryableMethodTranslatingExpressionVisitor CreateSubqueryVisitor()
        => new WindowFunctionsH2QueryableMethodTranslatingExpressionVisitor(this);
}
