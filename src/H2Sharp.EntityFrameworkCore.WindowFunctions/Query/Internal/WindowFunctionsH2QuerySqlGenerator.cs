using H2Sharp.EntityFrameworkCore.Query.Internal;
using Zomp.EFCore.WindowFunctions;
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
            WindowFunctionExpression { RowOrRange: H2WindowFrameRowOrRange frame } windowFunctionExpression
                => VisitH2WindowFunction(windowFunctionExpression, frame),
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

    private Expression VisitH2WindowFunction(
        WindowFunctionExpression function,
        H2WindowFrameRowOrRange frame)
    {
        Sql.Append(function.Function).Append("(");

        if (function.Arguments.Count == 0
            && function.Function.Equals("COUNT", StringComparison.OrdinalIgnoreCase))
        {
            Sql.Append("*");
        }
        else
        {
            for (var i = 0; i < function.Arguments.Count; i++)
            {
                if (i > 0)
                {
                    Sql.Append(", ");
                }

                _ = Visit(function.Arguments[i]);
            }
        }

        Sql.Append(") ");

        if (function.NullHandling is { } nullHandling)
        {
            Sql.Append(nullHandling == NullHandling.RespectNulls ? "RESPECT NULLS " : "IGNORE NULLS ");
        }

        Sql.Append("OVER(");

        if (function.Partitions.Count > 0)
        {
            Sql.Append("PARTITION BY ");
            for (var i = 0; i < function.Partitions.Count; i++)
            {
                if (i > 0)
                {
                    Sql.Append(", ");
                }

                _ = Visit(function.Partitions[i]);
            }

            Sql.Append(" ");
        }

        if (function.Orderings.Count > 0)
        {
            Sql.Append("ORDER BY ");
            for (var i = 0; i < function.Orderings.Count; i++)
            {
                if (i > 0)
                {
                    Sql.Append(", ");
                }

                _ = Visit(function.Orderings[i]);
            }

            Sql.Append(" ");
            AppendFrame(frame);
        }

        Sql.Append(")");
        return function;
    }

    private void AppendFrame(H2WindowFrameRowOrRange frame)
    {
        Sql.Append(frame.Unit switch
        {
            H2WindowFrameUnit.Groups => "GROUPS ",
            H2WindowFrameUnit.Range => "RANGE ",
            _ => "ROWS ",
        });

        if (frame.End is { })
        {
            Sql.Append("BETWEEN ");
            AppendFrameBound(frame.Start, isStart: true);
            Sql.Append(" AND ");
            AppendFrameBound(frame.End, isStart: false);
        }
        else
        {
            AppendFrameBound(frame.Start, isStart: true);
        }

        if (frame.Exclusion != H2WindowFrameExclusion.NoOthers)
        {
            Sql.Append(" EXCLUDE ");
            Sql.Append(frame.Exclusion switch
            {
                H2WindowFrameExclusion.CurrentRow => "CURRENT ROW",
                H2WindowFrameExclusion.Group => "GROUP",
                _ => "TIES",
            });
        }
    }

    private void AppendFrameBound(WindowFrame bound, bool isStart)
    {
        Sql.Append(bound.ToString());

        if (bound.IsDirectional)
        {
            var following = bound is BoundedWindowFrame bounded ? bounded.IsFollowing : !isStart;
            Sql.Append(following ? " FOLLOWING" : " PRECEDING");
        }
    }
}
