using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The maximums over the rows of the forum: the maximum of everything, the maximum within a
///     partition and the maximum within a frame.
/// </summary>
/// <remarks>
///     <para>
///         The expected answers are the answers of the reference H2 2.5: the same query, the same
///         data and the same SQL, run on the engine the port is a port of. The port has to say
///         the same thing.
///     </para>
///     <para>
///         H2 keeps the type of the column it takes the maximum of: the maximum of an
///         <c>INTEGER</c> is an <c>INTEGER</c>, the maximum of a <c>BIGINT</c> is a
///         <c>BIGINT</c>, and the maximum of a string is a string. The reader of the port hands
///         the answer over as it is, so the generic overload is the one that fits.
///     </para>
/// </remarks>
public class ForumMaxTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Max_of_everything_is_the_same_for_every_row()
    {
        using var database = Database(nameof(Max_of_everything_is_the_same_for_every_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max(p.Id, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, max => Assert.Equal("14", max));
    }

    [OracleFact]
    public void Max_of_the_expression_differs_from_the_max_of_the_column()
    {
        using var database = Database(nameof(Max_of_the_expression_differs_from_the_max_of_the_column));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                Max = EF.Functions.Max(p.Id, EF.Functions.Over()),
                MaxTimesTwo = EF.Functions.Max(p.Id * 2, EF.Functions.Over()),
            });

        var rows = ReferenceForum.Query(context, query);
        var actual = query.ToList();

        Assert.Equal(rows.Select(row => row[0]).ToArray(), actual.Select(row => row.Max?.ToString(CultureInfo.InvariantCulture)).ToArray());
        Assert.All(actual, row => Assert.Equal("14", row.Max?.ToString(CultureInfo.InvariantCulture)));

        Assert.Equal(rows.Select(row => row[1]).ToArray(), actual.Select(row => row.MaxTimesTwo?.ToString(CultureInfo.InvariantCulture)).ToArray());
        Assert.All(actual, row => Assert.Equal("28", row.MaxTimesTwo?.ToString(CultureInfo.InvariantCulture)));
    }

    [OracleFact]
    public void Max_with_an_order()
    {
        using var database = Database(nameof(Max_with_an_order));
        using var context = database.Context();

        var query = context.Topics
            .OrderBy(t => t.Id)
            .Select(t => EF.Functions.Max(t.ViewCount, EF.Functions.Over().OrderBy(t.ViewCount / 100)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        // The default frame of an ordered window is the running window up to the current row:
        // the maximum grows with the order, and stays the maximum of what has been seen.
        string[] wanted = ["1200", "640", "300", "890", "150", "420", "80"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_of_the_views_of_the_topics_of_a_forum()
    {
        using var database = Database(nameof(Max_of_the_views_of_the_topics_of_a_forum));
        using var context = database.Context();

        var query = context.Topics
            .OrderBy(t => t.Id)
            .Select(t => new
            {
                t.Id,
                t.ForumId,
                Max = EF.Functions.Max(t.ViewCount, EF.Functions.Over().PartitionBy(t.ForumId)),
            });

        var expected = ReferenceForum.Query(context, query).Select(row => row[2]).ToArray();
        var actual = query.ToList().Select(row => row.Max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["1200", "1200", "1200", "890", "890", "890", "80"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_of_a_column_that_is_not_always_there()
    {
        using var database = Database(nameof(Max_of_a_column_that_is_not_always_there));
        using var context = database.Context();

        var query = context.Topics
            .OrderBy(t => t.Id)
            .Select(t => EF.Functions.Max(t.ModeratorNote, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, max => Assert.Equal("The announcement is kept for the history.", max));
    }

    [OracleFact]
    public void Max_between_the_current_row_and_the_next()
    {
        using var database = Database(nameof(Max_between_the_current_row_and_the_next));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromCurrentRow().ToFollowing(1)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "14"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_between_two_preceding()
    {
        using var database = Database(nameof(Max_between_two_preceding));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromPreceding(2).ToPreceding(1)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string?[] wanted = [null, "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_between_two_following()
    {
        using var database = Database(nameof(Max_between_two_following));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromFollowing(1).ToFollowing(2)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string?[] wanted = ["3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "14", null];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_between_the_following_and_the_end()
    {
        using var database = Database(nameof(Max_between_the_following_and_the_end));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromFollowing(1).ToUnbounded()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string?[] wanted =
            ["14", "14", "14", "14", "14", "14", "14", "14", "14", "14", "14", "14", "14", null];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_within_a_partition()
    {
        using var database = Database(nameof(Max_within_a_partition));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max(p.Id, EF.Functions.Over().PartitionBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["4", "4", "4", "4", "6", "6", "7", "9", "9", "11", "11", "13", "13", "14"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_within_two_partitions()
    {
        using var database = Database(nameof(Max_within_two_partitions));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max(
                p.Id,
                EF.Functions.Over().PartitionBy(p.TopicId).ThenBy(p.AuthorId % 2)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["3", "4", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_of_a_wider_number()
    {
        using var database = Database(nameof(Max_of_a_wider_number));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max((long)p.Id, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, max => Assert.Equal("14", max));
    }

    [OracleFact]
    public void Max_of_a_number_written_as_a_string()
    {
        using var database = Database(nameof(Max_of_a_number_written_as_a_string));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Max(p.TopicId.ToString(), EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, max => Assert.Equal("7", max));
    }

    [OracleFact]
    public void Max_of_the_bytes_of_a_picture()
    {
        using var database = Database(nameof(Max_of_the_bytes_of_a_picture));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.Max(u.Avatar, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(Hex).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, max => Assert.Equal("09", max));
    }

    private static string Hex(byte[]? bytes)
        => bytes is null ? "NULL" : Convert.ToHexString(bytes);
}
