using H2Sharp.EntityFrameworkCore.Query.Internal;
using Zomp.EFCore.WindowFunctions.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// Factory for producing <see cref="WindowFunctionsH2ParameterBasedSqlProcessor"/> instances.
/// </summary>
public class WindowFunctionsH2ParameterBasedSqlProcessorFactory : H2ParameterBasedSqlProcessorFactory
{
    private readonly RelationalParameterBasedSqlProcessorDependencies _dependencies;

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2ParameterBasedSqlProcessorFactory"/> class.
    /// </summary>
    /// <param name="dependencies">Relational Parameter Based Sql Processor Dependencies.</param>
    public WindowFunctionsH2ParameterBasedSqlProcessorFactory(
        RelationalParameterBasedSqlProcessorDependencies dependencies)
        : base(dependencies)
    {
        _dependencies = dependencies;
    }

    /// <inheritdoc/>
    public override RelationalParameterBasedSqlProcessor Create(RelationalParameterBasedSqlProcessorParameters parameters)
        => new WindowFunctionsH2ParameterBasedSqlProcessor(_dependencies, parameters);
}
