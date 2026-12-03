using Zomp.EFCore.BinaryFunctions.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.BinaryFunctions.Query.Internal;

/// <summary>
/// Binary translator plugin factory for the H2 provider.
/// </summary>
public class H2BinaryTranslatorPluginFactory : BinaryTranslatorPluginFactory
{
    private readonly ISqlExpressionFactory _sqlExpressionFactory;
    private readonly IRelationalTypeMappingSource _relationalTypeMappingSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="H2BinaryTranslatorPluginFactory"/> class.
    /// </summary>
    /// <param name="sqlExpressionFactory">Instance of sql expression factory.</param>
    /// <param name="relationalTypeMappingSource">Instance relational type mapping source.</param>
    public H2BinaryTranslatorPluginFactory(
        ISqlExpressionFactory sqlExpressionFactory,
        IRelationalTypeMappingSource relationalTypeMappingSource)
        : base(sqlExpressionFactory, relationalTypeMappingSource)
    {
        _sqlExpressionFactory = sqlExpressionFactory;
        _relationalTypeMappingSource = relationalTypeMappingSource;
    }

    /// <inheritdoc/>
    public override BinaryTranslator Create()
        => new H2BinaryTranslator(_sqlExpressionFactory, _relationalTypeMappingSource);
}
