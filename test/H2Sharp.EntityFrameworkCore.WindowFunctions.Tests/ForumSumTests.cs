using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The sums over the rows of the forum.
/// </summary>
/// <remarks>
/// <para>
///     H2 sums into a 64-bit number, so the sums are asked for as <see cref="long" />: the
///     answer of <c>SUM</c> над <c>INTEGER</c> is a <c>BIGINT</c>, and the reader of the port
///     hands that number over as it is.
/// </para>
/// <para>
///     The expected answers are the answers of the reference H2 2.5: the same query, the same
///     data and the same SQL, run on the engine the port is a port of. The port has to say
///     the same thing.
/// </para>
/// </remarks>
public class ForumSumTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Sum_of_everything_is_the_same_for_every_row()
    {
        using var database = Database(nameof(Sum_of_everything_is_the_same_for_every_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Sum<int, long>(p.Id, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(sum => sum.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, sum => Assert.Equal("105", sum));
    }

    [OracleFact]
    public void Sum_within_a_partition()
    {
        using var database = Database(nameof(Sum_within_a_partition));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Sum<int, long>(p.Id, EF.Functions.Over().PartitionBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(sum => sum.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["10", "10", "10", "10", "11", "11", "7", "17", "17", "21", "21", "25", "25", "14"],
            actual);
    }

    [OracleFact]
    public void Sum_within_a_partition_and_an_order()
    {
        using var database = Database(nameof(Sum_within_a_partition_and_an_order));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Sum<int, long>(
                p.Id,
                EF.Functions.Over().OrderBy(p.Id).PartitionBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(sum => sum.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["1", "3", "6", "10", "5", "11", "7", "8", "17", "10", "21", "12", "25", "14"],
            actual);
    }

    [OracleFact]
    public void Sum_of_the_votes_of_the_posts_of_a_topic()
    {
        using var database = Database(nameof(Sum_of_the_votes_of_the_posts_of_a_topic));
        using var context = database.Context();

        var query = context.Votes
            .OrderBy(v => v.Id)
            .Select(v => new
            {
                v.Id,
                v.PostId,
                Sum = EF.Functions.Sum<int, long>(v.Value, EF.Functions.Over().PartitionBy(v.PostId)),
            });

        var expected = ReferenceForum.Query(context, query).Select(row => row[2]).ToArray();
        var actual = query.ToList().Select(row => row.Sum.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["2", "2", "0", "0", "1"], actual);
    }
}
