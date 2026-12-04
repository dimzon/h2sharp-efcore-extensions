using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The window functions that do not stand on their own: they are inside another window
///     function, inside the WHERE, inside the ORDER BY and inside a join.
/// </summary>
/// <remarks>
/// <para>
///     The expected answers are the answers of the reference H2 2.5: the same query, the same
///     data and the same SQL, run on the engine the port is a port of. The port has to say
///     the same thing.
/// </para>
/// <para>
///     A window function in the WHERE becomes a subquery: the rows are numbered in the inner
///     query and the outer query picks the numbers it wants. H2 2.5 takes such a query, and
///     the port does not read a condition over a window query yet.
/// </para>
/// </remarks>
public class ForumSubQueryTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void The_first_post_is_chosen_by_a_window_function_in_the_where()
    {
        using var database = Database(nameof(The_first_post_is_chosen_by_a_window_function_in_the_where));
        using var context = database.Context();

        var query = context.Posts
            .Where(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)) == 1);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(post => post.Id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1"], actual);
    }

    [OracleFact]
    public void The_first_post_of_every_topic_is_chosen_by_a_window_function_in_the_where()
    {
        using var database = Database(nameof(The_first_post_of_every_topic_is_chosen_by_a_window_function_in_the_where));
        using var context = database.Context();

        var query = context.Posts
            .Where(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.CreatedAt).PartitionBy(p.TopicId)) == 1)
            .OrderBy(p => p.Id);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(post => post.Id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1", "5", "7", "8", "10", "12", "14"], actual);
    }

    [OracleFact]
    public void The_only_post_is_chosen_by_a_window_function_in_the_where()
    {
        using var database = Database(nameof(The_only_post_is_chosen_by_a_window_function_in_the_where));
        using var context = database.Context();

        var query = context.Posts
            .Where(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)) == 1);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = context.Posts.Single(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)) == 1);

        string[] wanted = ["1"];
        Assert.Equal(expected, wanted);
        Assert.Equal(1, actual.Id);
    }

    [OracleFact]
    public void Two_window_functions_in_the_where_choose_the_same_post()
    {
        using var database = Database(nameof(Two_window_functions_in_the_where_choose_the_same_post));
        using var context = database.Context();

        var query = context.Posts
            .Where(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)) == 1
                || EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)) == 1);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(post => post.Id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1"], actual);
    }

    [OracleFact]
    public void A_window_function_inside_another_one()
    {
        using var database = Database(nameof(A_window_function_inside_another_one));
        using var context = database.Context();

        var query = context.Posts
            .Select(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(EF.Functions.Max(p.Id, EF.Functions.Over()))));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray();

        // The inner maximum is the same for every row, so the order of the outer numbers is the
        // order of the engine, and the numbers are compared as a set.
        Assert.Equal(expected.Order(), actual.Order());
        Assert.Equal(14, actual.Length);
    }

    [OracleFact]
    public void A_window_function_inside_another_one_inside_another_one()
    {
        using var database = Database(nameof(A_window_function_inside_another_one_inside_another_one));
        using var context = database.Context();

        var query = context.Posts
            .Select(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(
                EF.Functions.Max(EF.Functions.Max(p.Id, EF.Functions.Over()), EF.Functions.Over()))));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected.Order(), actual.Order());
        Assert.Equal(14, actual.Length);
    }

    [OracleFact]
    public void A_window_function_in_the_order()
    {
        using var database = Database(nameof(A_window_function_in_the_order));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)))
            .Select(p => p.Id);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(id => id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14"], actual);
    }

    [OracleFact]
    public void A_nested_window_function_in_the_order()
    {
        using var database = Database(nameof(A_nested_window_function_in_the_order));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(EF.Functions.Max(p.Id, EF.Functions.Over()))))
            .Select(p => p.Id);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(id => id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected.Order(), actual.Order());
        Assert.Equal(14, actual.Length);
    }

    [OracleFact]
    public void A_window_function_in_the_second_order()
    {
        using var database = Database(nameof(A_window_function_in_the_second_order));
        using var context = database.Context();

        var query = context.Posts
            .OrderByDescending(p => p.Id)
            .ThenBy(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)))
            .Select(p => p.Id);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(id => id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["14", "13", "12", "11", "10", "9", "8", "7", "6", "5", "4", "3", "2", "1"], actual);
    }

    [Fact(Skip = "The upstream rewrite of a window function inside a ThenBy is not implemented")]
    public void A_nested_window_function_in_the_second_order()
    {
        using var database = Database(nameof(A_nested_window_function_in_the_second_order));
        using var context = database.Context();

        var query = context.Posts
            .OrderByDescending(p => p.Id)
            .ThenBy(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(EF.Functions.Max(p.Id, EF.Functions.Over()))))
            .Select(p => p.Id);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(id => id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected.Order(), actual.Order());
        Assert.Equal(14, actual.Length);
    }

    [OracleFact]
    public void A_nested_window_function_in_the_where()
    {
        using var database = Database(nameof(A_nested_window_function_in_the_where));
        using var context = database.Context();

        var query = context.Posts
            .Where(p => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(EF.Functions.Max(p.Id, EF.Functions.Over()))) == 1);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(post => post.Id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1"], actual);
    }

    [OracleFact]
    public void The_dense_rank_in_the_where_chooses_a_group()
    {
        using var database = Database(nameof(The_dense_rank_in_the_where_chooses_a_group));
        using var context = database.Context();

        var query = context.Posts
            .Where(p => EF.Functions.DenseRank(EF.Functions.Over().OrderBy(p.TopicId)) == 2);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(post => post.Id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["5", "6"], actual);
    }

    [OracleFact]
    public void The_maximum_in_the_where_chooses_a_post()
    {
        using var database = Database(nameof(The_maximum_in_the_where_chooses_a_post));
        using var context = database.Context();

        var query = context.Posts
            .Where(p => EF.Functions.Max(p.Id, EF.Functions.Over().PartitionBy(p.TopicId)) == 14);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(post => post.Id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["14"], actual);
    }

    [OracleFact]
    public void A_select_and_a_where_of_a_window_function()
    {
        using var database = Database(nameof(A_select_and_a_where_of_a_window_function));
        using var context = database.Context();

        var query = context.Posts
            .Select(p => new { p, RowNumber = EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)) })
            .Where(w => w.p.Id < 10)
            .Where(w => w.RowNumber == 1)
            .Select(w => w.p.Id);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(id => id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1"], actual);
    }

    [OracleFact]
    public void A_window_function_in_a_select_and_in_a_where()
    {
        using var database = Database(nameof(A_window_function_in_a_select_and_in_a_where));
        using var context = database.Context();

        var part = context.Posts
            .Select(p => new { p, RowNumber = EF.Functions.RowNumber(EF.Functions.Over().OrderBy(p.Id)) })
            .Where(w => w.RowNumber == 1)
            .Select(w => new { w.RowNumber, w.p.Id });

        var query = context.Posts.Where(p => part.Select(w => w.Id).Contains(p.Id));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(post => post.Id.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1"], actual);
    }

    [OracleFact]
    public void A_join_with_a_window_function()
    {
        using var database = Database(nameof(A_join_with_a_window_function));
        using var context = database.Context();

        var query = context.Posts
            .Join(
                context.Posts.Select(post => new
                {
                    post.Id,
                    Rank = EF.Functions.RowNumber(EF.Functions.Over().OrderBy(post.Id)),
                }),
                left => left.Id,
                right => right.Id,
                (left, right) => new { right.Id, right.Rank })
            .OrderBy(row => row.Id);

        var expected = ReferenceForum.Query(context, query).Select(row => row[1]).ToArray();
        var actual = query.ToList().Select(row => row.Rank.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14"], actual);
    }

    [OracleFact]
    public void A_where_after_a_join_with_a_window_function()
    {
        using var database = Database(nameof(A_where_after_a_join_with_a_window_function));
        using var context = database.Context();

        var query = context.Posts
            .Join(
                context.Posts.Select(post => new
                {
                    post.Id,
                    Rank = EF.Functions.RowNumber(EF.Functions.Over().OrderBy(post.Id)),
                }),
                left => left.Id,
                right => right.Id,
                (left, right) => new { right.Id, right.Rank })
            .Where(row => row.Id != 3)
            .OrderBy(row => row.Id);

        var expected = ReferenceForum.Query(context, query).Select(row => row[1]).ToArray();
        var actual = query.ToList().Select(row => row.Rank.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1", "2", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14"], actual);
    }
}
