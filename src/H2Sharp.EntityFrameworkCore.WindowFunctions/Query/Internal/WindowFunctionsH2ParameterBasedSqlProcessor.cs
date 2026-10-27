using H2Sharp.EntityFrameworkCore.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// A class that processes the <see cref="SelectExpression"/> including window functions.
/// </summary>
public class WindowFunctionsH2ParameterBasedSqlProcessor : H2ParameterBasedSqlProcessor
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WindowFunctionsH2ParameterBasedSqlProcessor"/> class.
    /// </summary>
    /// <param name="dependencies">Service dependencies.</param>
    /// <param name="parameters">Processor parameters.</param>
    public WindowFunctionsH2ParameterBasedSqlProcessor(
        RelationalParameterBasedSqlProcessorDependencies dependencies,
        RelationalParameterBasedSqlProcessorParameters parameters)
        : base(dependencies, parameters)
    {
    }

    /// <inheritdoc/>
    protected override Expression ProcessSqlNullability(
        Expression selectExpression,
        IReadOnlyDictionary<string, object?> parametersValues,
        out bool canCache)
        => new WindowFunctionsH2SqlNullabilityProcessor(Dependencies, Parameters)
            .Process(selectExpression, parametersValues, out canCache);
}
