using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The windows over the rows that are not always there: the check for a null inside the
///     order, inside the expression of a maximum and inside the partition.
/// </summary>
/// <remarks>
///     <para>
///         The expected answers are the answers of the reference H2 2.5: the same query, the same
///         data and the same SQL, run on the engine the port is a port of. The port has to say
///         the same thing.
///     </para>
///     <para>
///         The check for a null is a check of a column, and H2 writes it as it is: the column is
///         either there or it is not, and the branch of the case is taken accordingly.
///     </para>
/// </remarks>
public class ForumNullTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Row_number_with_a_check_for_a_null_in_the_order()
    {
        using var database = Database(nameof(Row_number_with_a_check_for_a_null_in_the_order));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.RowNumber(EF.Functions.Over().OrderBy(u.BirthDate == null ? 1 : 2)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        // The birthdays that are not there come first in the order, so the row numbers of the
        // users who have them follow: the users in the answer are ordered by their ids.
        string[] wanted = ["3", "4", "1", "5", "2"];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Max_of_an_expression_with_a_check_for_a_null()
    {
        using var database = Database(nameof(Max_of_an_expression_with_a_check_for_a_null));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.Max(u.BirthDate == null ? u.Id : u.Id - 100, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, max => Assert.Equal("5", max));
    }

    [OracleFact]
    public void Max_within_a_partition_with_a_check_for_a_null()
    {
        using var database = Database(nameof(Max_within_a_partition_with_a_check_for_a_null));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.Max(
                u.Id,
                EF.Functions.Over().OrderByDescending(u.Id).PartitionBy(u.BirthDate == null ? 1 : 2)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(max => max?.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);

        string[] wanted = ["4", "4", "5", "4", "5"];
        Assert.Equal(wanted, actual);
    }
}
