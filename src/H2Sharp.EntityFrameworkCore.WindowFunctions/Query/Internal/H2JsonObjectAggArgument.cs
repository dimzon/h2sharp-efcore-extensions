using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
///     The single argument of <c>JSON_OBJECTAGG(KEY … VALUE …)</c>.
/// </summary>
/// <remarks>
///     H2 does not spell the aggregate's pair as two comma-separated arguments: the key is
///     introduced by <c>KEY</c> and the value by <c>VALUE</c>. The upstream window expression
///     prints its arguments through the SQL generator, so this node gives the pair the syntax
///     the generator can visit.
/// </remarks>
internal sealed class H2JsonObjectAggArgument : SqlExpression
{
    public H2JsonObjectAggArgument(
        SqlExpression key,
        SqlExpression value,
        RelationalTypeMapping? typeMapping)
        : base(typeof(string), typeMapping)
    {
        Key = key;
        Value = value;
    }

    public SqlExpression Key { get; }

    public SqlExpression Value { get; }

    public override Expression Quote()
        => throw new NotSupportedException(nameof(H2JsonObjectAggArgument) + " cannot be quoted");

    protected override Expression VisitChildren(ExpressionVisitor visitor)
    {
        var key = (SqlExpression)visitor.Visit(Key);
        var value = (SqlExpression)visitor.Visit(Value);

        return ReferenceEquals(key, Key) && ReferenceEquals(value, Value)
            ? this
            : new H2JsonObjectAggArgument(key, value, TypeMapping);
    }

    protected override void Print(ExpressionPrinter expressionPrinter)
    {
        _ = expressionPrinter.Append("KEY ");
        _ = expressionPrinter.Visit(Key);
        _ = expressionPrinter.Append(" VALUE ");
        _ = expressionPrinter.Visit(Value);
    }
}
