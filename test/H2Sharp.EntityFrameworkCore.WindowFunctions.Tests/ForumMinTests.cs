using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The minimums over the rows of the forum: the minimum of everything, the minimum within a
///     partition and the minimum within a frame.
/// </summary>
/// <remarks>
///     The expected answers come from the reference H2 2.5, exactly as in the maximum tests.
/// </remarks>
public class ForumMinTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Min_of_everything_is_the_same_for_every_row()
    {
        using var database = Database(nameof(Min_of_everything_is_the_same_for_every_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Min(p.Id, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(min => min?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, min => Assert.Equal("1", min));
    }

    [OracleFact]
    public void Min_with_an_order()
    {
        using var database = Database(nameof(Min_with_an_order));
        using var context = database.Context();

        var query = context.Topics
            .OrderBy(t => t.Id)
            .Select(t => EF.Functions.Min(t.ViewCount, EF.Functions.Over().OrderBy(t.ViewCount / 100)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(min => min?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
    }

    [OracleFact]
    public void Min_within_a_partition()
    {
        using var database = Database(nameof(Min_within_a_partition));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Min(p.Id, EF.Functions.Over().PartitionBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(min => min?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
    }

    [OracleFact]
    public void Min_between_the_current_row_and_the_next()
    {
        using var database = Database(nameof(Min_between_the_current_row_and_the_next));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Min(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromCurrentRow().ToFollowing(1)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(min => min?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        string?[] wanted = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Min_between_the_following_and_the_end()
    {
        using var database = Database(nameof(Min_between_the_following_and_the_end));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Min(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromFollowing(1).ToUnbounded()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(min => min?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
    }
}
