using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The ranks of the rows of the forum: the number of a row, the rank of a row and the
///     percentage of a row.
/// </summary>
/// <remarks>
///     <para>
///         The expected answers are the answers of the reference H2 2.5: the same query, the same
///         data and the same SQL, run on the engine the port is a port of. The port has to say
///         the same thing.
///     </para>
///     <para>
///         The ranks are counted in <c>BIGINT</c> and the percentage in
///         <c>DOUBLE PRECISION</c>, so the numbers are asked for as <see cref="long" /> and
///         <see cref="double" />.
///     </para>
/// </remarks>
public class ForumRankTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Row_number_of_everything()
    {
        using var database = Database(nameof(Row_number_of_everything));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.RowNumber(EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Row_number_within_a_partition()
    {
        using var database = Database(nameof(Row_number_within_a_partition));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id).PartitionBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(
            ["1", "2", "3", "4", "1", "2", "1", "1", "2", "1", "2", "1", "2", "1"],
            actual);
    }

    [OracleFact]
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

        string[] wanted = ["1", "2", "3", "4", "1", "2", "1", "1", "2", "1", "2", "1", "2", "1"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Rank_within_the_order()
    {
        using var database = Database(nameof(Rank_within_the_order));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Rank(EF.Functions.Over().OrderBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(rank => rank.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["1", "1", "1", "1", "5", "5", "7", "8", "8", "10", "10", "12", "12", "14"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Dense_rank_within_the_order()
    {
        using var database = Database(nameof(Dense_rank_within_the_order));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.DenseRank(EF.Functions.Over().OrderBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(rank => rank.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["1", "1", "1", "1", "2", "2", "3", "4", "4", "5", "5", "6", "6", "7"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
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

        string[] wanted = ["1", "3", "5", "2", "6", "4", "7"];
        Assert.Equal(wanted, actual);

        var expectedDense = ReferenceForum.Query(context, query).Select(row => row[3]).ToArray();
        var actualDense = query.ToList().Select(row => row.DenseRank.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expectedDense, actualDense);

        // The views of the topics are all different, so the rank and the dense rank count the
        // same: the topic with the most views is first, and the order of the ties is the order
        // of the ids.
        string[] wantedDense = ["1", "3", "5", "2", "6", "4", "7"];
        Assert.Equal(wantedDense, actualDense);
    }

    [OracleFact]
    public void Percent_rank_within_the_order()
    {
        using var database = Database(nameof(Percent_rank_within_the_order));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.PercentRank(EF.Functions.Over().OrderBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        AssertSameNumbers(expected, actual);

        double[] wanted =
        [
            0, 0, 0, 0,
            4d / 13, 4d / 13,
            6d / 13,
            7d / 13, 7d / 13,
            9d / 13, 9d / 13,
            11d / 13, 11d / 13,
            1,
        ];
        Assert.Equal(wanted, actual);
    }

    /// <summary>
    ///     Compares the numbers of the reference with the numbers of the port: the reference
    ///     writes them as strings, and the strings of the doubles are not the strings of .NET.
    /// </summary>
    private static void AssertSameNumbers(string?[] expected, double[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);

        for (var i = 0; i < expected.Length; i++)
        {
            var reference = double.Parse(expected[i]!, CultureInfo.InvariantCulture);
            Assert.Equal(reference, actual[i], 9);
        }
    }
}
