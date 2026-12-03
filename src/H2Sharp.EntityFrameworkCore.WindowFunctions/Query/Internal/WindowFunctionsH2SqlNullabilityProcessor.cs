using H2Sharp.EntityFrameworkCore.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.SqlExpressions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// A class that processes a SQL tree based on nullability of nodes to apply null semantics in use and optimize it based on parameter values.
/// </summary>
public class WindowFunctionsH2SqlNullabilityProcessor : H2SqlNullabilityProcessor
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2SqlNullabilityProcessor"/> class.
    /// </summary>
    /// <param name="dependencies">Relational Parameter Based Sql Processor Dependencies.</param>
    /// <param name="parameters">Processor parameters.</param>
    public WindowFunctionsH2SqlNullabilityProcessor(
        RelationalParameterBasedSqlProcessorDependencies dependencies,
        RelationalParameterBasedSqlProcessorParameters parameters)
        : base(dependencies, parameters)
    {
    }

    /// <inheritdoc/>
    protected override SqlExpression VisitCustomSqlExpression(
        SqlExpression sqlExpression,
        bool allowOptimizedExpansion,
        out bool nullable)
    {
        var result = sqlExpression switch
        {
            WindowFunctionExpression windowFunctionExpression
                => WindowFunctionsSqlNullabilityProcessorHelper.VisitWindowFunction(windowFunctionExpression, e => Visit(e, out _), out nullable),
            H2JsonObjectAggArgument argument
                => VisitJsonObjectAggArgument(argument, allowOptimizedExpansion, out nullable),
            _ => base.VisitCustomSqlExpression(sqlExpression, allowOptimizedExpansion, out nullable),
        };
        return result;
    }

    private SqlExpression VisitJsonObjectAggArgument(
        H2JsonObjectAggArgument argument,
        bool allowOptimizedExpansion,
        out bool nullable)
    {
        var key = Visit(argument.Key, allowOptimizedExpansion, out _);
        var value = Visit(argument.Value, allowOptimizedExpansion, out _);
        nullable = false;

        return ReferenceEquals(key, argument.Key) && ReferenceEquals(value, argument.Value)
            ? argument
            : new H2JsonObjectAggArgument(key, value, argument.TypeMapping);
    }
}
