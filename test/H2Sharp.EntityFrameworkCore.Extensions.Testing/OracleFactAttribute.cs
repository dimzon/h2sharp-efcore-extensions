using Xunit;

namespace H2Sharp.EntityFrameworkCore.Extensions.Testing;

/// <summary>
///     A fact that answers with the reference H2 on the JVM.
/// </summary>
/// <remarks>
///     Without the reference jar the fact is skipped, not failed: a missing reference is not a
///     defect of the adapter. The CI workflow builds the pinned jar and points
///     <c>H2SHARP_REFERENCE_H2_JAR</c> at it, so there the facts run.
/// </remarks>
public sealed class OracleFactAttribute : FactAttribute
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="OracleFactAttribute"/> class.
    /// </summary>
    public OracleFactAttribute()
    {
        if (!H2ReferenceOracle.IsAvailable)
        {
            Skip = "The reference H2 jar is not available; set H2SHARP_REFERENCE_H2_JAR.";
        }
    }
}
