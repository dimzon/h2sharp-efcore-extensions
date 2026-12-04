using System.Globalization;

using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The frame kinds of a window: <c>ROWS</c> and <c>RANGE</c>.
/// </summary>
public class ForumFrameTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void A_rows_frame_runs_from_the_start_to_the_current_row()
    {
        using var database = Database(nameof(A_rows_frame_runs_from_the_start_to_the_current_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(
                EF.Functions.Over().OrderBy(p.Id).Rows().FromUnbounded().ToCurrentRow()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList()
            .Select(count => count.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            Enumerable.Range(1, 14).Select(n => n.ToString(CultureInfo.InvariantCulture)),
            actual);
    }

    [OracleFact]
    public void A_range_frame_runs_from_the_start_to_the_current_row()
    {
        using var database = Database(nameof(A_range_frame_runs_from_the_start_to_the_current_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(
                EF.Functions.Over().OrderBy(p.Id).Range().FromUnbounded().ToCurrentRow()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList()
            .Select(count => count.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            Enumerable.Range(1, 14).Select(n => n.ToString(CultureInfo.InvariantCulture)),
            actual);
    }

    [OracleFact]
    public void The_window_is_ordered_by_two_columns()
    {
        using var database = Database(nameof(The_window_is_ordered_by_two_columns));
        using var context = database.Context();

        var query = context.Topics
            .OrderBy(t => t.Id)
            .Select(t => EF.Functions.RowNumber(
                EF.Functions.Over().OrderBy(t.ForumId).ThenBy(t.ViewCount)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList()
            .Select(number => number.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [OracleFact]
    public void A_rows_frame_excludes_the_current_row()
    {
        using var database = Database(nameof(A_rows_frame_excludes_the_current_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(
                EF.Functions.Over()
                    .OrderBy(p.Id)
                    .Rows()
                    .FromUnbounded()
                    .ToCurrentRow()
                    .ExcludeCurrentRow()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList()
            .Select(count => count.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal("0", actual[0]);
        Assert.Equal("13", actual[^1]);
    }

    [OracleFact]
    public void A_range_frame_excludes_the_ties_of_the_current_row()
    {
        using var database = Database(nameof(A_range_frame_excludes_the_ties_of_the_current_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(
                EF.Functions.Over()
                    .OrderBy(p.AuthorId)
                    .Range()
                    .ExcludeTies()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList()
            .Select(count => count.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [OracleFact]
    public void A_groups_frame_with_exclusion_runs()
    {
        using var database = Database(nameof(A_groups_frame_with_exclusion_runs));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(
                EF.Functions.Over()
                    .OrderBy(p.Id)
                    .Groups()
                    .GroupsFromUnbounded()
                    .GroupsToCurrentRow()
                    .GroupsExcludeCurrentRow()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList()
            .Select(count => count.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal("0", actual[0]);
        Assert.Equal("13", actual[^1]);
    }

    [OracleFact]
    public void A_groups_frame_with_group_exclusion_runs()
    {
        using var database = Database(nameof(A_groups_frame_with_group_exclusion_runs));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(
                EF.Functions.Over()
                    .OrderBy(p.AuthorId)
                    .Groups()
                    .GroupsFromPreceding(1)
                    .GroupsToCurrentRow()
                    .GroupsExcludeGroup()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList()
            .Select(count => count.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [OracleFact]
    public void A_groups_frame_with_ties_exclusion_runs()
    {
        using var database = Database(nameof(A_groups_frame_with_ties_exclusion_runs));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(
                EF.Functions.Over()
                    .OrderBy(p.AuthorId)
                    .Groups()
                    .GroupsFromUnbounded()
                    .GroupsToCurrentRow()
                    .GroupsExcludeTies()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList()
            .Select(count => count.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expected, actual);
    }
}
