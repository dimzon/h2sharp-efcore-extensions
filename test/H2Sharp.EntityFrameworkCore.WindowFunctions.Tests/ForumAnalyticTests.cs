using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The rows around a row: the row that follows it and the row that precedes it.
/// </summary>
/// <remarks>
///     <para>
///         The expected answers are the answers of the reference H2 2.5: the same query, the same
///         data and the same SQL, run on the engine the port is a port of. The port has to say
///         the same thing.
///     </para>
///     <para>
///         The nulls of a window are either respected or ignored: H2 writes
///         <c>RESPECT NULLS</c> and <c>IGNORE NULLS</c> after the call, and the answer of a
///         column that is not always there is either the neighbour or the last one that was
///         there.
///     </para>
/// </remarks>
public class ForumAnalyticTests
{
    private const int Offset = 2;
    private const int Default = 56;

    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Lead_by_two_rows()
    {
        using var database = Database(nameof(Lead_by_two_rows));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Lead(p.Id, Offset, Default, EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(lead => lead?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "56", "56"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Lead_by_two_rows_with_the_null_handling_left_out()
    {
        using var database = Database(nameof(Lead_by_two_rows_with_the_null_handling_left_out));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Lead(p.Id, Offset, Default, null, EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(lead => lead?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "56", "56"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Lead_that_respects_the_nulls()
    {
        using var database = Database(nameof(Lead_that_respects_the_nulls));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Lead(
                p.Id,
                Offset,
                Default,
                NullHandling.RespectNulls,
                EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(lead => lead?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "56", "56"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Lead_that_ignores_the_nulls()
    {
        using var database = Database(nameof(Lead_that_ignores_the_nulls));
        using var context = database.Context();

        var query = context.Topics
            .OrderBy(t => t.Id)
            .Select(t => EF.Functions.Lead(
                t.ModeratorNote,
                1,
                (string?)null,
                NullHandling.IgnoreNulls,
                EF.Functions.Over().OrderBy(t.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        Assert.Equal(expected, actual);

        string?[] wanted =
        [
            "Locked: the thread turned into a flame war.",
            "Locked: the thread turned into a flame war.",
            "The announcement is kept for the history.",
            "The announcement is kept for the history.",
            "The announcement is kept for the history.",
            "The announcement is kept for the history.",
            null,
        ];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Lag_by_one_row()
    {
        using var database = Database(nameof(Lag_by_one_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Lag(p.Id, EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(lag => lag?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string?[] wanted = [null, "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Lag_of_the_last_value_that_is_not_null(bool withDefault)
    {
        using var database = Database(nameof(Lag_of_the_last_value_that_is_not_null) + "_" + withDefault);
        using var context = database.Context();

        var query = withDefault
            ? context.Topics
                .OrderBy(t => t.Id)
                .Select(t => EF.Functions.Lag(
                    t.ModeratorNote,
                    0,
                    (string?)null,
                    NullHandling.IgnoreNulls,
                    EF.Functions.Over().OrderBy(t.Id)))
            : context.Topics
                .OrderBy(t => t.Id)
                .Select(t => EF.Functions.Lag(
                    t.ModeratorNote,
                    0,
                    NullHandling.IgnoreNulls,
                    EF.Functions.Over().OrderBy(t.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        Assert.Equal(expected, actual);

        string?[] wanted =
        [
            null,
            null,
            "Locked: the thread turned into a flame war.",
            null,
            null,
            null,
            "The announcement is kept for the history.",
        ];
        Assert.Equal(wanted, actual);
    }
}
