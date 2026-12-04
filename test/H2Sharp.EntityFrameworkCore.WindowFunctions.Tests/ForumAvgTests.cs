using H2Sharp.EntityFrameworkCore.Infrastructure;
using H2Sharp.EntityFrameworkCore.WindowFunctions;

namespace H2Sharp.EntityFrameworkCore.WindowFunctions.Tests;

/// <summary>
///     The averages over the rows of the forum.
/// </summary>
/// <remarks>
/// <para>
///     H2 answers an average of an integer with a <c>DOUBLE PRECISION</c>, and an average of a
///     double with a <c>DECFLOAT</c>: the port casts the answer of the engine to the type that
///     was asked for, and the number it hands over is the number the engine counted.
/// </para>
/// <para>
///     The averages are compared with the reference as numbers, not as strings: the reference
///     writes <c>7.0</c>, and the port writes <c>7</c>, and the numbers are one and the same.
/// </para>
/// </remarks>
public class ForumAvgTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseWindowFunctions());

    [OracleFact]
    public void Average_of_everything_is_the_same_for_every_row()
    {
        using var database = Database(nameof(Average_of_everything_is_the_same_for_every_row));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Avg<int, double>(p.Id, EF.Functions.Over()));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        AssertSameNumbers(expected, actual);
        Assert.All(actual, average => Assert.Equal(7.5, average, 9));
    }

    [OracleFact]
    public void Average_within_a_partition()
    {
        using var database = Database(nameof(Average_within_a_partition));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Avg<int, double>(p.Id, EF.Functions.Over().PartitionBy(p.TopicId)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        AssertSameNumbers(expected, actual);

        double[] wanted = [2.5, 2.5, 2.5, 2.5, 5.5, 5.5, 7, 8.5, 8.5, 10.5, 10.5, 12.5, 12.5, 14];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Average_of_a_double_within_a_partition()
    {
        using var database = Database(nameof(Average_of_a_double_within_a_partition));
        using var context = database.Context();

        var query = context.Posts
            .OrderBy(p => p.Id)
            .Select(p => EF.Functions.Avg<double, decimal>((double)p.Id, EF.Functions.Over().PartitionBy(p.AuthorId % 2)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        AssertSameNumbers(expected, actual);

        decimal[] wanted = [7.875m, 7m, 7.875m, 7m, 7m, 7.875m, 7.875m, 7m, 7.875m, 7m, 7.875m, 7.875m, 7m, 7.875m];
        Assert.Equal(wanted, actual);
    }

    [OracleFact]
    public void Average_of_a_number_that_is_not_always_there()
    {
        using var database = Database(nameof(Average_of_a_number_that_is_not_always_there));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.Avg<double, decimal>(
                u.BirthDate == null ? (double?)null : u.BirthDate.Value.Day,
                EF.Functions.Over().PartitionBy(u.Id % 2)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().ToArray();

        AssertSameNumbers(expected, actual);

        decimal[] wanted = [12m, 15.5m, 12m, 15.5m, 12m];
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

    /// <summary>
    ///     Compares the numbers of the reference with the numbers of the port: the reference
    ///     writes them as strings, and the strings of the decimals are not the strings of .NET.
    /// </summary>
    private static void AssertSameNumbers(string?[] expected, decimal[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);

        for (var i = 0; i < expected.Length; i++)
        {
            var reference = decimal.Parse(expected[i]!, CultureInfo.InvariantCulture);
            Assert.Equal(reference, actual[i], 9);
        }
    }
}
