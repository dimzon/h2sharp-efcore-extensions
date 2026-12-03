using Zomp.EFCore.WindowFunctions.Query.Internal;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Query.Internal;

/// <summary>
/// The plugin of the method call translators: the average of H2 comes first, the rest of the
/// window functions is the upstream's.
/// </summary>
internal sealed class H2WindowFunctionsTranslatorPlugin : IMethodCallTranslatorPlugin
{
    /// <summary>
    /// Initializes a new instance of the <see cref="H2WindowFunctionsTranslatorPlugin"/> class.
    /// </summary>
    /// <param name="windowFunctionsTranslatorPluginFactory">The factory of the upstream translator.</param>
    /// <param name="sqlExpressionFactory">Instance of sql expression factory.</param>
    /// <param name="typeMappingSource">Instance relational type mapping source.</param>
    public H2WindowFunctionsTranslatorPlugin(
        IWindowFunctionsTranslatorPluginFactory windowFunctionsTranslatorPluginFactory,
        ISqlExpressionFactory sqlExpressionFactory,
        IRelationalTypeMappingSource typeMappingSource)
    {
        var translator = windowFunctionsTranslatorPluginFactory.Create();
        Translators =
        [
            new H2WindowFrameTranslator(sqlExpressionFactory, typeMappingSource),
            new H2WindowFunctionsCustomTranslator(sqlExpressionFactory, typeMappingSource),
            new H2AverageTranslator(translator, sqlExpressionFactory, typeMappingSource),
            translator,
        ];
    }

    /// <inheritdoc/>
    public IEnumerable<IMethodCallTranslator> Translators { get; }
}
