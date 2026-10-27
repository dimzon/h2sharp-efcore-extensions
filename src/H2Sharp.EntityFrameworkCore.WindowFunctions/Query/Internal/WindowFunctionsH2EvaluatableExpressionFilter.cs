using H2Sharp.EntityFrameworkCore.Query.Internal;
using Microsoft.EntityFrameworkCore.Metadata;
using Zomp.EFCore.WindowFunctions.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// Evaluatable expression filter for H2 which knows the window functions.
/// </summary>
public class WindowFunctionsH2EvaluatableExpressionFilter : H2EvaluatableExpressionFilter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2EvaluatableExpressionFilter"/> class.
    /// </summary>
    /// <param name="dependencies">Service dependencies.</param>
    /// <param name="relationalDependencies">Relational service dependencies.</param>
    public WindowFunctionsH2EvaluatableExpressionFilter(
        EvaluatableExpressionFilterDependencies dependencies,
        RelationalEvaluatableExpressionFilterDependencies relationalDependencies)
        : base(dependencies, relationalDependencies)
    {
    }

    /// <inheritdoc/>
    public override bool IsEvaluatableExpression(Expression expression, IModel model)
        => WindowFunctionsEvaluatableExpressionFilter.IsEvaluatableExpression(expression)
        && base.IsEvaluatableExpression(expression, model);
}
