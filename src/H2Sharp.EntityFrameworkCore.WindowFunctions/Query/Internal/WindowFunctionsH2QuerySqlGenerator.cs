using H2Sharp.EntityFrameworkCore.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.SqlExpressions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// Query SQL generator for H2 which includes window functions operations.
/// </summary>
public class WindowFunctionsH2QuerySqlGenerator : H2QuerySqlGenerator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2QuerySqlGenerator"/> class.
    /// </summary>
    /// <param name="dependencies">Service dependencies.</param>
    /// <param name="typeMappingSource">Instance relational type mapping source.</param>
    /// <param name="reverseNullOrderingEnabled">Null Ordering.</param>
    public WindowFunctionsH2QuerySqlGenerator(
        QuerySqlGeneratorDependencies dependencies,
        IRelationalTypeMappingSource typeMappingSource,
        bool reverseNullOrderingEnabled)
        : base(dependencies, typeMappingSource, reverseNullOrderingEnabled)
    {
    }

    /// <inheritdoc/>
    protected override Expression VisitExtension(Expression extensionExpression)
        => extensionExpression switch
        {
            H2JsonObjectAggArgument argument => VisitJsonObjectAggArgument(argument),
            WindowFunctionExpression windowFunctionExpression => this.VisitWindowFunction(windowFunctionExpression),
            _ => base.VisitExtension(extensionExpression),
        };

    private Expression VisitJsonObjectAggArgument(H2JsonObjectAggArgument argument)
    {
        Sql.Append("KEY ");
        _ = Visit(argument.Key);
        Sql.Append(" VALUE ");
        _ = Visit(argument.Value);
        return argument;
    }
}
