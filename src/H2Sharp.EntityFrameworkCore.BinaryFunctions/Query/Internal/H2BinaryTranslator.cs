using Zomp.EFCore.BinaryFunctions.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.BinaryFunctions.Query.Internal;

/// <summary>
/// A SQL translator for the binary functions in H2.
/// </summary>
/// <remarks>
/// <para>
/// H2 2.5 keeps the bytes in a VARBINARY and converts a value into the bytes with the conversions
/// it has: an integer becomes as many bytes as its type is wide, a UUID becomes sixteen bytes in the
/// order it is written, a string becomes its UTF-8 bytes. A boolean has no conversion in H2 2.5 and
/// is written as the byte it stands for.
/// </para>
/// <para>
/// H2 2.5 reads the bytes of a number back: a VARBINARY of two, four or eight bytes is a smallint,
/// an integer or a bigint. The cast of a number into a number of another width therefore goes
/// through the bytes, the way the upstream does it for PostgreSQL.
/// </para>
/// </remarks>
public class H2BinaryTranslator : BinaryTranslator
{
    private static readonly bool[] SubstringArgumentsPropagateNullability = [true, true, true];

    private readonly ISqlExpressionFactory _sqlExpressionFactory;
    private readonly RelationalTypeMapping? _byteArrayTypeMapping;

    /// <summary>
    /// Initializes a new instance of the <see cref="H2BinaryTranslator"/> class.
    /// </summary>
    /// <param name="sqlExpressionFactory">Instance of sql expression factory.</param>
    /// <param name="relationalTypeMappingSource">Instance relational type mapping source.</param>
    public H2BinaryTranslator(
        ISqlExpressionFactory sqlExpressionFactory,
        IRelationalTypeMappingSource relationalTypeMappingSource)
        : base(sqlExpressionFactory, relationalTypeMappingSource)
    {
        _sqlExpressionFactory = sqlExpressionFactory;
        _byteArrayTypeMapping = relationalTypeMappingSource.FindMapping(typeof(byte[]));
    }

    /// <inheritdoc/>
    protected override SqlExpression GetBytes(SqlExpression sqlExpression)
    {
        // H2 2.5 has no conversion from a boolean to the bytes, and the boolean is one byte:
        // the case writes the byte itself.
        if (sqlExpression.Type == typeof(bool) || sqlExpression.Type == typeof(bool?))
        {
            return BooleanBytes(sqlExpression);
        }

        // The other types are converted by H2 2.5 itself: an integer becomes as many bytes as its
        // type is wide, a UUID becomes sixteen bytes, a string becomes its UTF-8 bytes.
        return base.GetBytes(sqlExpression);
    }

    /// <inheritdoc/>
    protected override SqlExpression BinaryCast(SqlExpression sqlExpression, Type toType)
    {
        if (Width(sqlExpression.Type) is not { } from || Width(toType) is not { } to)
        {
            // The bits of a floating point number are not a number, and H2 2.5 reads no number
            // out of the bytes of one.
            return base.BinaryCast(sqlExpression, toType);
        }

        if (to >= from)
        {
            // The target is not narrower than the source: the value is the value, read as the
            // wider number.
            return _sqlExpressionFactory.Convert(sqlExpression, toType);
        }

        // The target is narrower: the bytes of the value are cut to the width of the target and
        // read as the target. H2 2.5 reads a number out of the bytes of two, four or eight of them.
        var bytes = _sqlExpressionFactory.Convert(
            _sqlExpressionFactory.ApplyDefaultTypeMapping(sqlExpression),
            typeof(byte[]),
            _byteArrayTypeMapping);

        var cut = _sqlExpressionFactory.Function(
            "SUBSTRING",
            [
                bytes,
                new SqlConstantExpression(from - to + 1, null),
                new SqlConstantExpression(to, null),
            ],
            nullable: true,
            argumentsPropagateNullability: SubstringArgumentsPropagateNullability,
            typeof(byte[]),
            _byteArrayTypeMapping);

        return _sqlExpressionFactory.Convert(cut, toType);
    }

    /// <summary>
    /// The bytes of a boolean: the byte it stands for, and nothing for a boolean that is not there.
    /// </summary>
    /// <param name="sqlExpression">The boolean.</param>
    /// <returns>The expression of the bytes.</returns>
    private SqlExpression BooleanBytes(SqlExpression sqlExpression)
    {
        var whenClauses = new List<CaseWhenClause>();

        if (sqlExpression.Type == typeof(bool?))
        {
            whenClauses.Add(new CaseWhenClause(
                _sqlExpressionFactory.IsNull(sqlExpression),
                _sqlExpressionFactory.Constant(null, typeof(byte[]), _byteArrayTypeMapping)));
        }

        whenClauses.Add(new CaseWhenClause(
            sqlExpression,
            _sqlExpressionFactory.Constant(new byte[] { 1 }, _byteArrayTypeMapping)));

        return _sqlExpressionFactory.Case(
            whenClauses,
            _sqlExpressionFactory.Constant(new byte[] { 0 }, _byteArrayTypeMapping));
    }

    /// <summary>
    /// The width of the integral type in bytes, the width the bytes of the value have.
    /// </summary>
    /// <param name="type">The type of the value.</param>
    /// <returns>The width in bytes, or <see langword="null"/> when the type is not integral.</returns>
    private static int? Width(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        return type switch
        {
            _ when type == typeof(byte) || type == typeof(sbyte) => 1,
            _ when type == typeof(short) || type == typeof(ushort) => 2,
            _ when type == typeof(int) || type == typeof(uint) => 4,
            _ when type == typeof(long) || type == typeof(ulong) => 8,
            _ => null,
        };
    }
}
