using System.Text.Json;

using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Zomp.EFCore.WindowFunctions.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
///     Translates the H2 window functions that the upstream translator does not know.
/// </summary>
/// <remarks>
///     The translation itself is the upstream one: the adapter only names the H2 function and
///     asks the upstream parser to build the same window expression. The SQL generator of the
///     upstream package therefore renders the result, including the <c>OVER</c> clause.
/// </remarks>
internal sealed class H2WindowFunctionsCustomTranslator : WindowFunctionsTranslator, IMethodCallTranslator
{
    private static readonly IReadOnlyDictionary<string, string> Names =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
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
        };

    private readonly ISqlExpressionFactory sqlExpressionFactory;
    private readonly IRelationalTypeMappingSource typeMappingSource;

    public H2WindowFunctionsCustomTranslator(
        ISqlExpressionFactory sqlExpressionFactory,
        IRelationalTypeMappingSource typeMappingSource)
        : base(sqlExpressionFactory)
    {
        this.sqlExpressionFactory = sqlExpressionFactory;
        this.typeMappingSource = typeMappingSource;
    }

    public new SqlExpression? Translate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger)
    {
        if (method.DeclaringType != typeof(H2WindowFunctionsExtensions)
            || !Names.TryGetValue(method.Name, out var function))
        {
            return method.DeclaringType == typeof(H2WindowFunctionsExtensions)
                && method.Name == nameof(H2WindowFunctionsExtensions.JsonObjectAgg)
                    ? TranslateJsonObjectAgg(arguments)
                    : null;
        }

        var translation = Parse(arguments, function);

        if (function == "MEDIAN")
        {
            var medianMapping = typeMappingSource.FindMapping(typeof(double));
            return medianMapping is null
                ? translation
                : sqlExpressionFactory.Convert(translation, typeof(double), medianMapping);
        }

        if (function == "JSON_ARRAYAGG")
        {
            var jsonMapping = typeMappingSource.FindMapping(typeof(JsonDocument), "json");
            return jsonMapping is null
                ? translation
                : sqlExpressionFactory.Convert(translation, typeof(JsonDocument), jsonMapping);
        }

        var mapping = typeMappingSource.FindMapping(method.ReturnType);
        return mapping is null
            ? translation
            : sqlExpressionFactory.ApplyTypeMapping(translation, mapping);
    }

    private SqlExpression TranslateJsonObjectAgg(IReadOnlyList<SqlExpression> arguments)
    {
        var rewritten = new List<SqlExpression>(arguments.Count - 1)
        {
            arguments[0],
            new H2JsonObjectAggArgument(
                arguments[1],
                arguments[2],
                typeMappingSource.FindMapping(typeof(string))),
        };
        rewritten.AddRange(arguments.Skip(3));

        var translation = Parse(rewritten, "JSON_OBJECTAGG");
        var jsonMapping = typeMappingSource.FindMapping(typeof(JsonDocument), "json");

        return jsonMapping is null
            ? translation
            : sqlExpressionFactory.Convert(translation, typeof(JsonDocument), jsonMapping);
    }
}
