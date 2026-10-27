using System.Globalization;
using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The window functions over the forum: the counts, the ranks and the running totals of the
///     rows the forum is made of.
/// </summary>
/// <remarks>
///     <para>
///         The expected answers are the answers of the reference H2 2.5: the same query, the same
///         data and the same SQL, run on the engine the port is a port of. The port has to say
///         the same thing.
///     </para>
///     <para>
///         The counts and the sums are asked for as <see cref="long" />: H2 counts and sums into
///         a 64-bit number, and the reader of the engine hands that number over as it is.
///     </para>
///     <para>
///         The forms the engine does not read yet are marked as the gaps of the engine they are,
///         and the reasons are in <c>docs/DIVERGENCES.md</c>.
///     </para>
/// </remarks>
public class ForumWindowFunctionsTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [Fact]
    public void Count_of_the_posts_is_the_same_for_every_row()
    {
        using var database = Database(nameof(Count_of_the_posts_is_the_same_for_every_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Count<long>(EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(count => count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, count => Assert.Equal("14", count));
    }

    [Fact]
    public void Count_of_the_posts_of_a_topic()
    {
        using var database = Database(nameof(Count_of_the_posts_of_a_topic));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.TopicId,
                Count = EF.Functions.Count<int, long>(p.Id, EF.Functions.Over().PartitionBy(p.TopicId)),
            });

        var expected = ReferenceForum.Query(context, query).Select(row => row[2]).ToArray();
        var actual = query.ToList().Select(row => row.Count.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["4", "4", "4", "4", "2", "2", "1", "2", "2", "2", "2", "2", "2", "1"],
            actual);
    }

    [Fact]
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
        var actual = query.ToList().Select(row => row.Max!.Value.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1200", "1200", "1200", "890", "890", "890", "80"], actual);
    }

    [Fact]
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

    [Fact]
    public void Row_number_of_the_posts_of_a_topic()
    {
        using var database = Database(nameof(Row_number_of_the_posts_of_a_topic));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.TopicId,
                RowNumber = EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.CreatedAt).PartitionBy(p.TopicId)),
            });

        var expected = ReferenceForum.Query(context, query).Select(row => row[2]).ToArray();
        var actual = query.ToList().Select(row => row.RowNumber.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["1", "2", "3", "4", "1", "2", "1", "1", "2", "1", "2", "1", "2", "1"],
            actual);
    }

    [Fact]
    public void Rank_of_the_topics_by_their_views()
    {
        using var database = Database(nameof(Rank_of_the_topics_by_their_views));
        using var context = database.Context();

        var query = context.Topics
            .OrderBy(t => t.Id)
            .Select(t => new
            {
                t.Id,
                t.ViewCount,
                Rank = EF.Functions.Rank(EF.Functions.Over().OrderByDescending(t.ViewCount)),
                DenseRank = EF.Functions.DenseRank(EF.Functions.Over().OrderByDescending(t.ViewCount)),
            });

        var expected = ReferenceForum.Query(context, query).Select(row => row[2]).ToArray();
        var actual = query.ToList().Select(row => row.Rank.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1", "3", "5", "2", "6", "4", "7"], actual);
    }

    [Fact]
    public void Lead_and_lag_over_the_posts_of_a_topic()
    {
        using var database = Database(nameof(Lead_and_lag_over_the_posts_of_a_topic));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                Lead = EF.Functions.Lead(p.Id, 1, (int?)0, EF.Functions.Over().OrderBy(p.CreatedAt).PartitionBy(p.TopicId)),
                Lag = EF.Functions.Lag(p.Id, EF.Functions.Over().OrderBy(p.CreatedAt).PartitionBy(p.TopicId)),
            });

        var expected = ReferenceForum.Query(context, query).Select(row => row[1]).ToArray();
        var actual = query.ToList().Select(row => row.Lead!.Value.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal("0", actual[^1]);
    }

    [Fact]
    [Trait("Category", "BlockedByPort")]
    public void The_first_post_of_a_topic_is_chosen_by_a_window_function_in_the_where()
    {
        using var database = Database(nameof(The_first_post_of_a_topic_is_chosen_by_a_window_function_in_the_where));
        using var context = database.Context();

        var query = context.Posts
            .Where(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.CreatedAt).PartitionBy(p.TopicId)) == 1)
            .OrderBy(p => p.Id);

        var result = query.ToList();

        Assert.Equal(7, result.Count);
    }
}
