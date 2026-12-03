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
            return null;
        }

        var translation = Parse(arguments, function);
        var mapping = typeMappingSource.FindMapping(method.ReturnType);
        return mapping is null
            ? translation
            : sqlExpressionFactory.ApplyTypeMapping(translation, mapping);
    }
}
