using H2Sharp.EntityFrameworkCore.Infrastructure.Internal;
using H2Sharp.EntityFrameworkCore.Storage.Internal;
using Zomp.EFCore.BinaryFunctions.Storage.Internal;

namespace H2Sharp.EntityFrameworkCore.BinaryFunctions.Storage.Internal;

/// <summary>
/// Binary type mapping source for the H2 provider.
/// </summary>
/// <remarks>
/// <para>
/// H2 has no fixed length binary type of its own: the bytes are a VARBINARY of any length. The
/// fixed byte array of the upstream therefore takes the mapping of the byte array.
/// </para>
/// </remarks>
/// <param name="dependencies">Type mapping source dependencies.</param>
/// <param name="relationalDependencies">Relational type mapping source dependencies.</param>
/// <param name="sqlGenerationHelper">The SQL generation helper.</param>
/// <param name="options">Options for H2.</param>
public class BinaryH2TypeMappingSource(
    TypeMappingSourceDependencies dependencies,
    RelationalTypeMappingSourceDependencies relationalDependencies,
    ISqlGenerationHelper sqlGenerationHelper,
    IH2SingletonOptions options)
    : H2TypeMappingSource(dependencies, relationalDependencies, sqlGenerationHelper, options)
{
    /// <inheritdoc/>
    protected override RelationalTypeMapping? FindMapping(in RelationalTypeMappingInfo mappingInfo)
        => mappingInfo.ClrType is not { } type
            || !type.IsGenericType
            || type.GetGenericTypeDefinition() != typeof(FixedByteArray<>)
            ? base.FindMapping(mappingInfo)
            : ((IRelationalTypeMappingSource)this).FindMapping(typeof(byte[]));
}
