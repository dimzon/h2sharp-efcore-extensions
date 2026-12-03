using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Zomp.EFCore.WindowFunctions.Clauses;
using Zomp.EFCore.WindowFunctions.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.SqlExpressions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>The unit of an H2 window frame.</summary>
internal enum H2WindowFrameUnit
{
    Rows,
    Range,
    Groups,
}

/// <summary>The <c>EXCLUDE</c> clause of an H2 window frame.</summary>
internal enum H2WindowFrameExclusion
{
    NoOthers,
    CurrentRow,
    Group,
    Ties,
}

/// <summary>
///     The frame of an H2 window: <c>ROWS</c>, <c>RANGE</c> or <c>GROUPS</c>, with an optional
///     <c>EXCLUDE</c> clause.
/// </summary>
/// <remarks>
///     Upstream's <see cref="RowOrRangeExpression" /> can express only <c>ROWS</c>/<c>RANGE</c>
///     and has no exclusion. This subtype carries the two H2 extras; the H2 SQL generator
///     renders it, and the upstream generator is left untouched for the frames it knows.
/// </remarks>
internal sealed class H2WindowFrameRowOrRange : RowOrRangeExpression
{
    public H2WindowFrameRowOrRange(
        H2WindowFrameUnit unit,
        WindowFrame start,
        WindowFrame? end,
        H2WindowFrameExclusion exclusion)
        : base(unit == H2WindowFrameUnit.Rows, start, end)
    {
        Unit = unit;
        Exclusion = exclusion;
    }

    public H2WindowFrameUnit Unit { get; }

    public H2WindowFrameExclusion Exclusion { get; }

    public H2WindowFrameRowOrRange WithStart(WindowFrame start)
        => new(Unit, start, End, Exclusion);

    public H2WindowFrameRowOrRange WithEnd(WindowFrame? end)
        => new(Unit, Start, end, Exclusion);

    public H2WindowFrameRowOrRange WithExclusion(H2WindowFrameExclusion exclusion)
        => new(Unit, Start, End, exclusion);

    protected override void Print(ExpressionPrinter expressionPrinter)
    {
        _ = expressionPrinter.Append(Unit.ToString().ToUpperInvariant());
        _ = expressionPrinter.Append(" ");
        _ = expressionPrinter.Append(Start.ToString()!);

        if (End is { })
        {
            _ = expressionPrinter.Append(" AND ");
            _ = expressionPrinter.Append(End.ToString()!);
        }

        if (Exclusion != H2WindowFrameExclusion.NoOthers)
        {
            _ = expressionPrinter.Append(" EXCLUDE ");
            _ = expressionPrinter.Append(Exclusion.ToString().ToUpperInvariant());
        }
    }
}

/// <summary>
///     The H2-specific frame while it is being built by the fluent API.
/// </summary>
/// <remarks>
///     The upstream <c>OverExpression</c> is internal, so the adapter keeps the partitions and
///     orderings it read from it and builds the final <c>WindowFunctionExpression</c> itself.
/// </remarks>
internal sealed class H2WindowFrameExpression : SqlExpression
{
    public H2WindowFrameExpression(
        IReadOnlyList<SqlExpression> partitions,
        IReadOnlyList<OrderingExpression> orderings,
        H2WindowFrameRowOrRange frame)
        : base(typeof(OverClause), typeMapping: null)
    {
        Partitions = partitions;
        Orderings = orderings;
        Frame = frame;
    }

    public IReadOnlyList<SqlExpression> Partitions { get; }

    public IReadOnlyList<OrderingExpression> Orderings { get; }

    public H2WindowFrameRowOrRange Frame { get; }

    public H2WindowFrameExpression WithFrame(H2WindowFrameRowOrRange frame)
        => new(Partitions, Orderings, frame);

    public override Expression Quote()
        => throw new NotSupportedException(nameof(H2WindowFrameExpression) + " cannot be quoted");

    protected override Expression VisitChildren(ExpressionVisitor visitor)
    {
        var changed = false;
        var partitions = new List<SqlExpression>(Partitions.Count);
        foreach (var partition in Partitions)
        {
            var visited = (SqlExpression)visitor.Visit(partition);
            changed |= !ReferenceEquals(visited, partition);
            partitions.Add(visited);
        }

        var orderings = new List<OrderingExpression>(Orderings.Count);
        foreach (var ordering in Orderings)
        {
            var visited = (OrderingExpression)visitor.Visit(ordering);
            changed |= !ReferenceEquals(visited, ordering);
            orderings.Add(visited);
        }

        return changed ? new H2WindowFrameExpression(partitions, orderings, Frame) : this;
    }

    protected override void Print(ExpressionPrinter expressionPrinter)
    {
        _ = expressionPrinter.Append("H2 FRAME (");
        expressionPrinter.VisitCollection(Partitions);
        _ = expressionPrinter.Append(") ");
        _ = expressionPrinter.Append(Frame.ToString());
    }
}
