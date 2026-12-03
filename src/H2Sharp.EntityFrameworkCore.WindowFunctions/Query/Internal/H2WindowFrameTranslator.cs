using System.Reflection;

using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Zomp.EFCore.WindowFunctions;
using Zomp.EFCore.WindowFunctions.Clauses;
using Zomp.EFCore.WindowFunctions.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.SqlExpressions;
using ZompDbFunctionsExtensions = Zomp.EFCore.WindowFunctions.DbFunctionsExtensions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
///     Translates the H2 <c>GROUPS</c>/<c>EXCLUDE</c> frame chain and the window functions that
///     use it. The frame is built by this adapter because the upstream frame expression has no
///     <c>GROUPS</c> unit and no exclusion.
/// </summary>
internal sealed class H2WindowFrameTranslator(
    ISqlExpressionFactory sqlExpressionFactory,
    IRelationalTypeMappingSource typeMappingSource) : IMethodCallTranslator
{
    private static readonly IReadOnlyDictionary<string, string> WindowFunctionNames =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [nameof(ZompDbFunctionsExtensions.Count)] = "COUNT",
            [nameof(ZompDbFunctionsExtensions.Sum)] = "SUM",
            [nameof(ZompDbFunctionsExtensions.Avg)] = "AVG",
            [nameof(ZompDbFunctionsExtensions.Min)] = "MIN",
            [nameof(ZompDbFunctionsExtensions.Max)] = "MAX",
            [nameof(ZompDbFunctionsExtensions.RowNumber)] = "ROW_NUMBER",
            [nameof(ZompDbFunctionsExtensions.Rank)] = "RANK",
            [nameof(ZompDbFunctionsExtensions.DenseRank)] = "DENSE_RANK",
            [nameof(ZompDbFunctionsExtensions.PercentRank)] = "PERCENT_RANK",
            [nameof(ZompDbFunctionsExtensions.Lag)] = "LAG",
            [nameof(ZompDbFunctionsExtensions.Lead)] = "LEAD",
            [nameof(H2WindowFunctionsExtensions.CumeDist)] = "CUME_DIST",
            [nameof(H2WindowFunctionsExtensions.Ntile)] = "NTILE",
            [nameof(H2WindowFunctionsExtensions.FirstValue)] = "FIRST_VALUE",
            [nameof(H2WindowFunctionsExtensions.LastValue)] = "LAST_VALUE",
            [nameof(H2WindowFunctionsExtensions.NthValue)] = "NTH_VALUE",
            [nameof(H2WindowFunctionsExtensions.RatioToReport)] = "RATIO_TO_REPORT",
            [nameof(H2WindowFunctionsExtensions.ListAgg)] = "LISTAGG",
            [nameof(H2WindowFunctionsExtensions.ArrayAgg)] = "ARRAY_AGG",
            [nameof(H2WindowFunctionsExtensions.Median)] = "MEDIAN",
            [nameof(H2WindowFunctionsExtensions.JsonArrayAgg)] = "JSON_ARRAYAGG",
            [nameof(H2WindowFunctionsExtensions.JsonObjectAgg)] = "JSON_OBJECTAGG",
        };

    public SqlExpression? Translate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger)
    {
        if (method.DeclaringType == typeof(H2WindowFrameExtensions))
        {
            return TranslateFrameMethod(method.Name, arguments);
        }

        if (!arguments.Any(argument => argument is H2WindowFrameExpression))
        {
            return null;
        }

        return TranslateWindowFunction(method, arguments);
    }

    private SqlExpression? TranslateFrameMethod(string name, IReadOnlyList<SqlExpression> arguments)
    {
        switch (name)
        {
            case nameof(H2WindowFrameExtensions.Groups):
            {
                var (partitions, orderings, _) = ReadOver(arguments[0]);
                return new H2WindowFrameExpression(
                    partitions,
                    orderings,
                    new H2WindowFrameRowOrRange(
                        H2WindowFrameUnit.Groups,
                        new UnboundedWindowFrame(),
                        end: null,
                        H2WindowFrameExclusion.NoOthers));
            }

            case nameof(H2WindowFrameExtensions.GroupsFromUnbounded):
                return WithStart(arguments, new UnboundedWindowFrame());
            case nameof(H2WindowFrameExtensions.GroupsFromCurrentRow):
                return WithStart(arguments, new CurrentRowWindowFrame());
            case nameof(H2WindowFrameExtensions.GroupsFromPreceding):
                return WithStart(arguments, new BoundedWindowFrame(ToUInt(arguments[1]), IsFollowing: false));
            case nameof(H2WindowFrameExtensions.GroupsFromFollowing):
                return WithStart(arguments, new BoundedWindowFrame(ToUInt(arguments[1]), IsFollowing: true));

            case nameof(H2WindowFrameExtensions.GroupsToCurrentRow):
                return WithEnd(arguments, new CurrentRowWindowFrame());
            case nameof(H2WindowFrameExtensions.GroupsToUnbounded):
                return WithEnd(arguments, new UnboundedWindowFrame());
            case nameof(H2WindowFrameExtensions.GroupsToPreceding):
                return WithEnd(arguments, new BoundedWindowFrame(ToUInt(arguments[1]), IsFollowing: false));
            case nameof(H2WindowFrameExtensions.GroupsToFollowing):
                return WithEnd(arguments, new BoundedWindowFrame(ToUInt(arguments[1]), IsFollowing: true));

            case nameof(H2WindowFrameExtensions.GroupsExcludeCurrentRow):
                return WithExclusion(arguments, H2WindowFrameExclusion.CurrentRow);
            case nameof(H2WindowFrameExtensions.GroupsExcludeGroup):
                return WithExclusion(arguments, H2WindowFrameExclusion.Group);
            case nameof(H2WindowFrameExtensions.GroupsExcludeTies):
                return WithExclusion(arguments, H2WindowFrameExclusion.Ties);
            case nameof(H2WindowFrameExtensions.GroupsExcludeNoOthers):
                return WithExclusion(arguments, H2WindowFrameExclusion.NoOthers);

            case nameof(H2WindowFrameExtensions.ExcludeCurrentRow):
                return WithExclusion(arguments, H2WindowFrameExclusion.CurrentRow);
            case nameof(H2WindowFrameExtensions.ExcludeGroup):
                return WithExclusion(arguments, H2WindowFrameExclusion.Group);
            case nameof(H2WindowFrameExtensions.ExcludeTies):
                return WithExclusion(arguments, H2WindowFrameExclusion.Ties);
            case nameof(H2WindowFrameExtensions.ExcludeNoOthers):
                return WithExclusion(arguments, H2WindowFrameExclusion.NoOthers);

            default:
                return null;
        }
    }

    private static H2WindowFrameExpression Frame(IReadOnlyList<SqlExpression> arguments)
        => arguments[0] as H2WindowFrameExpression
            ?? throw new InvalidOperationException("The H2 frame must be built before its bounds");

    private static H2WindowFrameExpression WithStart(
        IReadOnlyList<SqlExpression> arguments,
        WindowFrame start)
    {
        var frame = Frame(arguments);
        return frame.WithFrame(frame.Frame.WithStart(start));
    }

    private static H2WindowFrameExpression WithEnd(
        IReadOnlyList<SqlExpression> arguments,
        WindowFrame end)
    {
        var frame = Frame(arguments);
        return frame.WithFrame(frame.Frame.WithEnd(end));
    }

    private static H2WindowFrameExpression WithExclusion(
        IReadOnlyList<SqlExpression> arguments,
        H2WindowFrameExclusion exclusion)
    {
        if (arguments[0] is H2WindowFrameExpression frame)
        {
            return frame.WithFrame(frame.Frame.WithExclusion(exclusion));
        }

        var (partitions, orderings, rowsOrRange) = ReadOver(arguments[0]);
        if (rowsOrRange is null)
        {
            throw new InvalidOperationException(
                "Ensure Rows, Range or Groups is called before EXCLUDE");
        }

        return new H2WindowFrameExpression(
            partitions,
            orderings,
            rowsOrRange.WithExclusion(exclusion));
    }

    private SqlExpression? TranslateWindowFunction(
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments)
    {
        if (!WindowFunctionNames.TryGetValue(method.Name, out var function))
        {
            return null;
        }

        var frame = arguments.Last(argument => argument is H2WindowFrameExpression) as H2WindowFrameExpression
            ?? throw new InvalidOperationException("The H2 frame is missing");

        NullHandling? nullHandling = null;
        var direct = new List<SqlExpression>();

        for (var i = 1; i < arguments.Count; i++)
        {
            var argument = arguments[i];

            if (argument is H2WindowFrameExpression)
            {
                break;
            }

            if (argument is SqlConstantExpression constant && constant.Type == typeof(NullHandling))
            {
                nullHandling = (NullHandling?)constant.Value;
                continue;
            }

            direct.Add(sqlExpressionFactory.ApplyDefaultTypeMapping(argument));
        }

        if (function == "JSON_OBJECTAGG")
        {
            direct =
            [
                new H2JsonObjectAggArgument(
                    direct[0],
                    direct[1],
                    typeMappingSource.FindMapping(typeof(string))),
            ];
        }

        var mapping = function switch
        {
            "MEDIAN" => typeMappingSource.FindMapping(typeof(double)),
            "JSON_ARRAYAGG" or "JSON_OBJECTAGG" => typeMappingSource.FindMapping(
                typeof(System.Text.Json.JsonDocument), "json"),
            _ => typeMappingSource.FindMapping(method.ReturnType),
        };

        return new WindowFunctionExpression(
            function,
            direct,
            nullHandling,
            frame.Partitions,
            frame.Orderings,
            frame.Frame,
            mapping);
    }

    private static (
        IReadOnlyList<SqlExpression> Partitions,
        IReadOnlyList<OrderingExpression> Orderings,
        H2WindowFrameRowOrRange? RowsOrRange)
        ReadOver(SqlExpression over)
    {
        var type = over.GetType();
        var ordering = type.GetProperty("OrderingExpression", BindingFlags.Public | BindingFlags.Instance)?.GetValue(over);
        var partition = type.GetProperty("PartitionByExpression", BindingFlags.Public | BindingFlags.Instance)?.GetValue(over);

        var orderings = (ordering?.GetType()
            .GetProperty("List", BindingFlags.Public | BindingFlags.Instance)?
            .GetValue(ordering) as IEnumerable<OrderingExpression>)?.ToArray() ?? [];

        var partitions = (partition?.GetType()
            .GetProperty("List", BindingFlags.Public | BindingFlags.Instance)?
            .GetValue(partition) as IEnumerable<SqlExpression>)?.ToArray() ?? [];

        var rowsOrRange = ordering?.GetType()
            .GetProperty("RowOrRangeClause", BindingFlags.Public | BindingFlags.Instance)?
            .GetValue(ordering) as RowOrRangeExpression;

        return (
            partitions,
            orderings,
            rowsOrRange is null
                ? null
                : new H2WindowFrameRowOrRange(
                    rowsOrRange.IsRows ? H2WindowFrameUnit.Rows : H2WindowFrameUnit.Range,
                    rowsOrRange.Start,
                    rowsOrRange.End,
                    H2WindowFrameExclusion.NoOthers));
    }

    private static uint ToUInt(SqlExpression expression)
        => expression is SqlConstantExpression { Value: uint value }
            ? value
            : throw new InvalidOperationException("A frame bound must be a constant number of groups");
}
