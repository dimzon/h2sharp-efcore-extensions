using H2Sharp.EntityFrameworkCore.Infrastructure.Internal;
using H2Sharp.EntityFrameworkCore.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// Factory for generating <see cref="WindowFunctionsH2QuerySqlGenerator"/>.
/// </summary>
public class WindowFunctionsH2QuerySqlGeneratorFactory : H2QuerySqlGeneratorFactory
{
    private readonly QuerySqlGeneratorDependencies _dependencies;
    private readonly IRelationalTypeMappingSource _typeMappingSource;
    private readonly IH2SingletonOptions _h2SingletonOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2QuerySqlGeneratorFactory"/> class.
    /// </summary>
    /// <param name="dependencies">Service dependencies.</param>
    /// <param name="typeMappingSource">Instance relational type mapping source.</param>
    /// <param name="h2SingletonOptions">Options for H2.</param>
    public WindowFunctionsH2QuerySqlGeneratorFactory(
        QuerySqlGeneratorDependencies dependencies,
        IRelationalTypeMappingSource typeMappingSource,
        IH2SingletonOptions h2SingletonOptions)
        : base(dependencies, typeMappingSource, h2SingletonOptions)
    {
        _dependencies = dependencies;
        _typeMappingSource = typeMappingSource;
        _h2SingletonOptions = h2SingletonOptions;
    }

    /// <inheritdoc/>
    public override QuerySqlGenerator Create()
        => new WindowFunctionsH2QuerySqlGenerator(
            _dependencies,
            _typeMappingSource,
            _h2SingletonOptions.ReverseNullOrderingEnabled);
}
