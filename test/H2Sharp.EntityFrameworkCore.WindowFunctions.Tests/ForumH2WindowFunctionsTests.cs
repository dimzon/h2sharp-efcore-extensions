using System.Globalization;
using System.Text.Json;

using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The H2 window functions that are not in the upstream API: they are supplied by the
///     adapter and translated into the same window expression the upstream uses.
/// </summary>
public class ForumH2WindowFunctionsTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Cume_dist_of_the_ordered_rows()
    {
        using var database = Database(nameof(Cume_dist_of_the_ordered_rows));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.CumeDist(EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList();

        Assert.Equal(expected.Length, actual.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(double.Parse(expected[i]!, CultureInfo.InvariantCulture), actual[i], 12);
        }

        Assert.Equal(1.0, actual[^1], 12);
    }

    [OracleFact]
    public void Ntile_splits_the_ordered_rows()
    {
        using var database = Database(nameof(Ntile_splits_the_ordered_rows));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Ntile(3, EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal("3", actual[^1]);
    }

    [OracleFact]
    public void First_and_last_value_of_the_whole_frame()
    {
        using var database = Database(nameof(First_and_last_value_of_the_whole_frame));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                First = EF.Functions.FirstValue(
                    p.Id, EF.Functions.Over().OrderBy(p.Id).Rows().FromUnbounded().ToUnbounded()),
                Last = EF.Functions.LastValue(
                    p.Id, EF.Functions.Over().OrderBy(p.Id).Rows().FromUnbounded().ToUnbounded()),
            });

        var expected = ReferenceForum.Query(context, query);
        var actual = query.ToList();

        Assert.Equal(expected.Select(row => row[0]).ToArray(), actual.Select(row => row.First.ToString(CultureInfo.InvariantCulture)).ToArray());
        Assert.Equal(expected.Select(row => row[1]).ToArray(), actual.Select(row => row.Last.ToString(CultureInfo.InvariantCulture)).ToArray());
    }

    [OracleFact]
    public void The_nth_value_of_the_frame()
    {
        using var database = Database(nameof(The_nth_value_of_the_frame));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.NthValue(
                p.Id, 2, EF.Functions.Over().OrderBy(p.Id).Rows().FromUnbounded().ToUnbounded()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, value => Assert.Equal("2", value));
    }

    [OracleFact]
    public void Ratio_to_report_within_a_partition()
    {
        using var database = Database(nameof(Ratio_to_report_within_a_partition));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.RatioToReport(p.Id, EF.Functions.Over().PartitionBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList();

        Assert.Equal(expected.Length, actual.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(double.Parse(expected[i]!, CultureInfo.InvariantCulture), actual[i], 12);
        }
    }

    [OracleFact]
    public void List_agg_joins_the_values_of_the_frame()
    {
        using var database = Database(nameof(List_agg_joins_the_values_of_the_frame));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.ListAgg(
                p.Id, ",", EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList();

        Assert.Equal(expected, actual);
        Assert.Equal("1,2,3,4,5,6,7,8,9,10,11,12,13,14", actual[^1]);
    }

    [OracleFact]
    public void Array_agg_collects_the_values_of_the_frame()
    {
        using var database = Database(nameof(Array_agg_collects_the_values_of_the_frame));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.ArrayAgg(p.Id, EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query);
        var actual = query.ToList();

        Assert.Equal(expected.Count, actual.Count);
        Assert.Equal(Enumerable.Range(1, 14), actual[^1]);
    }

    [OracleFact]
    public void Median_of_the_frame()
    {
        using var database = Database(nameof(Median_of_the_frame));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Median(p.Id, EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList();

        Assert.Equal(expected.Length, actual.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(double.Parse(expected[i]!, CultureInfo.InvariantCulture), actual[i], 12);
        }
    }

    [OracleFact]
    public void Json_array_agg_collects_the_values_of_the_frame()
    {
        using var database = Database(nameof(Json_array_agg_collects_the_values_of_the_frame));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.JsonArrayAgg(p.Id, EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList();

        Assert.Equal(expected.Length, actual.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(
                JsonDocument.Parse(expected[i]!).RootElement.GetRawText(),
                actual[i].RootElement.GetRawText());
        }

        Assert.Equal(
            "[1,2,3,4,5,6,7,8,9,10,11,12,13,14]",
            actual[^1].RootElement.GetRawText());
    }

    [OracleFact]
    public void Json_object_agg_collects_the_pairs_of_the_frame()
    {
        using var database = Database(nameof(Json_object_agg_collects_the_pairs_of_the_frame));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.JsonObjectAgg(
                p.Id, p.AuthorId, EF.Functions.Over().OrderBy(p.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList();

        Assert.Equal(expected.Length, actual.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(
                JsonDocument.Parse(expected[i]!).RootElement.GetRawText(),
                actual[i].RootElement.GetRawText());
        }
    }
}
