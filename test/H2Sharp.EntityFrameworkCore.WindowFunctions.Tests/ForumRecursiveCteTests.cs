using Microsoft.EntityFrameworkCore;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     Recursive common table expressions run through the H2Sharp EF Core provider.
/// </summary>
public sealed class ForumRecursiveCteTests
{
    [OracleFact]
    public void Recursive_cte_is_read_through_the_provider()
    {
        using var database = ForumDatabase.Filled(
            nameof(Recursive_cte_is_read_through_the_provider), options => options.UseWindowFunctions());
        using var context = database.Context();

        var query = context.Database.SqlQueryRaw<int>(
            """
            WITH RECURSIVE CTE(N) AS (
                SELECT 1
                UNION ALL
                SELECT N + 1 FROM CTE WHERE N < 100
            )
            SELECT SUM(N) AS "Value" FROM CTE
            """);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["5050"], actual);
    }

    [OracleFact]
    public void Recursive_cte_can_read_a_table()
    {
        using var database = ForumDatabase.Filled(
            nameof(Recursive_cte_can_read_a_table), options => options.UseWindowFunctions());
        using var context = database.Context();

        var query = context.Database.SqlQueryRaw<int>(
            """
            WITH RECURSIVE POST_CHAIN(ID) AS (
                SELECT MIN("Id") FROM "Posts"
                UNION ALL
                SELECT P."Id" FROM "Posts" P JOIN POST_CHAIN C ON P."Id" = C.ID + 1
            )
            SELECT COUNT(*) AS "Value" FROM POST_CHAIN
            """);

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["14"], actual);
    }
}
