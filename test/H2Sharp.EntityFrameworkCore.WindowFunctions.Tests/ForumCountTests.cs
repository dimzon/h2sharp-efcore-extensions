using System.Globalization;
using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The counts over the rows of the forum: the count of everything, the count of the rows
///     around a row and the count within a partition.
/// </summary>
/// <remarks>
///     <para>
///         The frames of the windows are the frames of SQL: «от текущей строки до следующей»
///         пишется как <c>ROWS BETWEEN CURRENT ROW AND 1 FOLLOWING</c>.
///     </para>
///     <para>
///         The expected answers are the answers of the reference H2 2.5: тот же запрос, те же
///         данные и тот же SQL, на движке, портом которого является порт.
///     </para>
/// </remarks>
public class ForumCountTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Count_of_everything_is_the_same_for_every_row()
    {
        using var database = Database(nameof(Count_of_everything_is_the_same_for_every_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<int, long>(p.Id, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, count => Assert.Equal("14", count));
    }

    [OracleFact]
    public void Count_of_the_rows_is_the_same_for_every_row()
    {
        using var database = Database(nameof(Count_of_the_rows_is_the_same_for_every_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, count => Assert.Equal("14", count));
    }

    [OracleFact]
    public void Count_of_the_column_that_is_not_always_there()
    {
        using var database = Database(nameof(Count_of_the_column_that_is_not_always_there));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.Count<DateOnly?, long>(u.BirthDate, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, count => Assert.Equal("3", count));
    }

    [OracleFact]
    public void Count_between_the_current_row_and_the_next()
    {
        using var database = Database(nameof(Count_between_the_current_row_and_the_next));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<int, long>(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromCurrentRow().ToFollowing(1)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "1"],
            actual);
    }

    [OracleFact]
    public void Count_between_two_preceding()
    {
        using var database = Database(nameof(Count_between_two_preceding));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<int, long>(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromPreceding(2).ToPreceding(1)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["0", "1", "2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "2"], actual);
    }

    [OracleFact]
    public void Count_between_two_following()
    {
        using var database = Database(nameof(Count_between_two_following));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<int, long>(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromFollowing(1).ToFollowing(2)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "2", "1", "0"],
            actual);
    }

    [OracleFact]
    public void Count_between_the_following_and_the_end()
    {
        using var database = Database(nameof(Count_between_the_following_and_the_end));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<int, long>(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).Rows().FromFollowing(1).ToUnbounded()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["13", "12", "11", "10", "9", "8", "7", "6", "5", "4", "3", "2", "1", "0"],
            actual);
    }

    [OracleFact]
    public void Count_within_a_partition()
    {
        using var database = Database(nameof(Count_within_a_partition));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<int, long>(p.Id, EF.Functions.Over().PartitionBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["4", "4", "4", "4", "2", "2", "1", "2", "2", "2", "2", "2", "2", "1"],
            actual);
    }

    [OracleFact]
    public void Count_within_two_partitions()
    {
        using var database = Database(nameof(Count_within_two_partitions));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<int, long>(
                p.Id,
                EF.Functions.Over().PartitionBy(p.TopicId).ThenBy(p.AuthorId % 2)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["2", "2", "2", "2", "1", "1", "1", "1", "1", "1", "1", "1", "1", "1"],
            actual);
    }

    [OracleFact]
    public void Count_of_a_wider_number()
    {
        using var database = Database(nameof(Count_of_a_wider_number));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long, long>(p.Id, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, count => Assert.Equal("14", count));
    }
}
