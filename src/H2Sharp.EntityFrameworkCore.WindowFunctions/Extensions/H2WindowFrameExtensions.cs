using Zomp.EFCore.WindowFunctions.Clauses;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions;

/// <summary>
///     The H2 <c>GROUPS</c> frame and the <c>EXCLUDE</c> clause.
/// </summary>
/// <remarks>
///     The upstream window-functions core exposes <c>ROWS</c> and <c>RANGE</c> only. The H2
///     adapter keeps the same fluent shape and returns the public <see cref="OrderByClause" />
///     marker, which is an <see cref="OverClause" />, so the result can be passed to any window
///     function of the upstream core or of this package.
/// </remarks>
public static class H2WindowFrameExtensions
{
    /// <summary>
    ///     Starts a <c>GROUPS</c> frame.
    /// </summary>
    /// <param name="orderBy">The ordered window clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause Groups(this OrderByClause orderBy)
        => throw new InvalidOperationException("GROUPS is a server-side clause");

    /// <summary>
    ///     Starts the frame at the unbounded preceding row.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsFromUnbounded(this OrderByClause frame)
        => throw new InvalidOperationException("The frame start is a server-side clause");

    /// <summary>
    ///     Starts the frame at the current row.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsFromCurrentRow(this OrderByClause frame)
        => throw new InvalidOperationException("The frame start is a server-side clause");

    /// <summary>
    ///     Starts the frame the given number of groups before the current group.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <param name="value">The number of groups.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsFromPreceding(this OrderByClause frame, uint value)
        => throw new InvalidOperationException("The frame start is a server-side clause");

    /// <summary>
    ///     Starts the frame the given number of groups after the current group.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <param name="value">The number of groups.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsFromFollowing(this OrderByClause frame, uint value)
        => throw new InvalidOperationException("The frame start is a server-side clause");

    /// <summary>
    ///     Ends the frame at the current row.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsToCurrentRow(this OrderByClause frame)
        => throw new InvalidOperationException("The frame end is a server-side clause");

    /// <summary>
    ///     Ends the frame at the unbounded following row.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsToUnbounded(this OrderByClause frame)
        => throw new InvalidOperationException("The frame end is a server-side clause");

    /// <summary>
    ///     Ends the frame the given number of groups before the current group.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <param name="value">The number of groups.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsToPreceding(this OrderByClause frame, uint value)
        => throw new InvalidOperationException("The frame end is a server-side clause");

    /// <summary>
    ///     Ends the frame the given number of groups after the current group.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <param name="value">The number of groups.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsToFollowing(this OrderByClause frame, uint value)
        => throw new InvalidOperationException("The frame end is a server-side clause");

    /// <summary>
    ///     Excludes the current row from the frame.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsExcludeCurrentRow(this OrderByClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Excludes the current group from the frame.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsExcludeGroup(this OrderByClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Excludes the current group except the current row.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsExcludeTies(this OrderByClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Does not exclude anything; the default.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause GroupsExcludeNoOthers(this OrderByClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Excludes the current row from a <c>ROWS</c> or <c>RANGE</c> frame.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause ExcludeCurrentRow(this RowsOrRangeClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Excludes the current row from a <c>ROWS</c> or <c>RANGE</c> frame.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause ExcludeCurrentRow(this OrderByClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Excludes the current group from a <c>ROWS</c> or <c>RANGE</c> frame.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause ExcludeGroup(this RowsOrRangeClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Excludes the current group from a <c>ROWS</c> or <c>RANGE</c> frame.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause ExcludeGroup(this OrderByClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Excludes the current group except the current row from a <c>ROWS</c> or <c>RANGE</c>
    ///     frame.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause ExcludeTies(this RowsOrRangeClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Excludes the current group except the current row from a <c>ROWS</c> or <c>RANGE</c>
    ///     frame.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause ExcludeTies(this OrderByClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Does not exclude anything from a <c>ROWS</c> or <c>RANGE</c> frame; the default.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause ExcludeNoOthers(this RowsOrRangeClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");

    /// <summary>
    ///     Does not exclude anything from a <c>ROWS</c> or <c>RANGE</c> frame; the default.
    /// </summary>
    /// <param name="frame">The frame clause.</param>
    /// <returns>The frame clause.</returns>
    public static OrderByClause ExcludeNoOthers(this OrderByClause frame)
        => throw new InvalidOperationException("EXCLUDE is a server-side clause");
}
