using Microsoft.EntityFrameworkCore.Diagnostics;
using Zomp.EFCore.WindowFunctions.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.SqlExpressions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// The average of H2: the engine answers it with a type of its own, and the answer is brought to
/// the type the caller asked for.
/// </summary>
/// <remarks>
///     <para>
///         H2 2.5 answers <c>AVG</c> over an integer with <c>DOUBLE PRECISION</c>, over a
///         <c>BIGINT</c> or a <c>NUMERIC</c> with <c>NUMERIC</c> and over a
///         <c>DOUBLE PRECISION</c> with <c>DECFLOAT</c>. The caller asks for a type of its own,
///         and the answer is brought to it, so that the value is read as the type that was asked
///         for.
///     </para>
///     <para>
///         A decimal is cast to <c>DECFLOAT</c>, the type of H2 that holds a decimal exactly: a
///         <c>NUMERIC</c> without a scale has no decimals at all and rounds the answer away.
///     </para>
///     <para>
///         The answer is left alone when the engine already answers with that type: the shorter
///         SQL is the one that means the same thing.
///     </para>
/// </remarks>
internal sealed class H2AverageTranslator(
    WindowFunctionsTranslator translator,
    ISqlExpressionFactory sqlExpressionFactory,
    IRelationalTypeMappingSource typeMappingSource) : IMethodCallTranslator
{
    /// <summary>
    /// The store type of the answer of a decimal average.
    /// </summary>
    private const string DecimalFloat = "decfloat";

    /// <inheritdoc/>
    public SqlExpression? Translate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger)
    {
        if (method.DeclaringType != typeof(Zomp.EFCore.WindowFunctions.DbFunctionsExtensions)
            || method.Name != nameof(Zomp.EFCore.WindowFunctions.DbFunctionsExtensions.Avg))
        {
            return null;
        }

        var average = translator.Translate(instance, method, arguments, logger);
        if (average is not WindowFunctionExpression window || arguments.Count < 2)
        {
            return average;
        }

        var asked = Nullable.GetUnderlyingType(method.ReturnType) ?? method.ReturnType;
        var value = Nullable.GetUnderlyingType(arguments[1].Type) ?? arguments[1].Type;
        var answered = Answered(value);

        if (answered is null || answered == asked)
        {
            return average;
        }

        var mapping = asked == typeof(decimal)
            ? typeMappingSource.FindMapping(asked, DecimalFloat)
            : typeMappingSource.FindMapping(asked);

        return mapping is null ? average : sqlExpressionFactory.Convert(window, asked, mapping);
    }

    /// <summary>
    /// The type H2 answers the average of the type with, as .NET reads it.
    /// </summary>
    /// <param name="value">The type of the averaged value.</param>
    /// <returns>The type of the answer, or null when the type is not a number.</returns>
    private static Type? Answered(Type value)
        => value == typeof(byte) || value == typeof(short) || value == typeof(int) || value == typeof(float)
            ? typeof(double)
            : value == typeof(long) || value == typeof(decimal) || value == typeof(double)
                ? typeof(decimal)
                : null;
}
