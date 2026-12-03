using H2Sharp.EntityFrameworkCore.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.BinaryFunctions.Query.Internal;

/// <summary>
/// Query SQL generator for H2 which includes the binary operations.
/// </summary>
public class BinaryH2QuerySqlGenerator : H2QuerySqlGenerator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BinaryH2QuerySqlGenerator"/> class.
    /// </summary>
    /// <param name="dependencies">Service dependencies.</param>
    /// <param name="typeMappingSource">Instance relational type mapping source.</param>
    /// <param name="reverseNullOrderingEnabled">Null Ordering.</param>
    public BinaryH2QuerySqlGenerator(
        QuerySqlGeneratorDependencies dependencies,
        IRelationalTypeMappingSource typeMappingSource,
        bool reverseNullOrderingEnabled)
        : base(dependencies, typeMappingSource, reverseNullOrderingEnabled)
    {
    }

    /// <inheritdoc/>
    protected override string GetOperator(SqlBinaryExpression e)
        => e.OperatorType switch
        {
            // The bytes are joined with the pipes, the operator H2 2.5 has for the concatenation
            // of the binary strings. The plus is the addition of the numbers.
            ExpressionType.Add when
                e.Type == typeof(byte[]) ||
                e.Left.TypeMapping?.ClrType == typeof(byte[]) ||
                e.Right.TypeMapping?.ClrType == typeof(byte[])
                => " || ",
            _ => base.GetOperator(e),
        };
}
