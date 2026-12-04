using H2Sharp.EntityFrameworkCore.BinaryFunctions;

namespace H2Sharp.EntityFrameworkCore.BinaryFunctions.Tests;

/// <summary>
///     The binary functions over the forum: the bytes of the numbers, of the names and of the
///     pictures of the people who write in it.
/// </summary>
/// <remarks>
/// <para>
///     The expected answers are the answers of the reference H2 2.5: the same query, the same
///     data and the same SQL, run on the engine the port is a port of. The port has to say
///     the same thing.
/// </para>
/// <para>
///     The bytes of H2 are big endian, the way the bytes of PostgreSQL are: a number of four
///     bytes is written the way it is read, from the most significant byte to the least.
/// </para>
/// <para>
///     The forms the engine does not read yet are marked as the gaps of the engine they are,
///     and the reasons are in <c>docs/DIVERGENCES.md</c>.
/// </para>
/// </remarks>
public class ForumBinaryFunctionsTests
{
    private static ForumDatabase Database(string name)
        => ForumDatabase.Filled(name, options => options.UseBinaryFunctions());

    [OracleFact]
    public void The_bytes_of_the_id_of_a_person_are_the_id_in_big_endian()
    {
        using var database = Database(nameof(The_bytes_of_the_id_of_a_person_are_the_id_in_big_endian));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.GetBytes(u.Id));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(Hex).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["00000001", "00000002", "00000003", "00000004", "00000005"], actual);
    }

    [OracleFact]
    public void The_bytes_of_a_number_that_is_not_there_are_nothing()
    {
        using var database = Database(nameof(The_bytes_of_a_number_that_is_not_there_are_nothing));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.GetBytes((int?)u.Reputation));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(Hex).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["000001A4", "0000017C", "000000FA", "0000005A", "00000000"], actual);
    }

    [OracleFact]
    public void The_bytes_of_a_boolean_are_the_byte_it_stands_for()
    {
        using var database = Database(nameof(The_bytes_of_a_boolean_are_the_byte_it_stands_for));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.GetBytes(u.IsBanned));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(Hex).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["00", "00", "00", "00", "01"], actual);
    }

    [OracleFact]
    public void The_bytes_of_a_uuid_are_sixteen_bytes_in_the_order_it_is_written()
    {
        using var database = Database(nameof(The_bytes_of_a_uuid_are_sixteen_bytes_in_the_order_it_is_written));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.GetBytes(u.PublicKey));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(Hex).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal("11111111111111111111111111111111", actual[0]);
    }

    [OracleFact]
    public void The_bytes_of_two_numbers_are_joined()
    {
        using var database = Database(nameof(The_bytes_of_two_numbers_are_joined));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.Concat(EF.Functions.GetBytes(u.Id), EF.Functions.GetBytes(u.Reputation)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(Hex).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["00000001000001A4", "000000020000017C"], actual[..2]);
    }

    [OracleFact]
    public void The_bytes_of_a_uuid_and_of_a_number_are_joined()
    {
        using var database = Database(nameof(The_bytes_of_a_uuid_and_of_a_number_are_joined));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.Concat(EF.Functions.GetBytes(u.PublicKey), EF.Functions.GetBytes(u.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(Hex).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal("1111111111111111111111111111111100000001", actual[0]);
    }

    [OracleFact]
    public void A_part_of_the_bytes_is_taken()
    {
        using var database = Database(nameof(A_part_of_the_bytes_is_taken));
        using var context = database.Context();

        var query = context.Users
            .Where(u => u.UserName == "ada")
            .Select(u => EF.Functions.Substring(u.Avatar, 1, 2));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(Hex).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["0102"], actual);
    }

    [OracleFact]
    public void The_number_comes_back_from_its_bytes()
    {
        using var database = Database(nameof(The_number_comes_back_from_its_bytes));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.ToValue<int>(EF.Functions.GetBytes(u.Id)));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number!.Value.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1", "2", "3", "4", "5"], actual);
    }

    [OracleFact]
    public void The_bytes_of_a_number_are_read_as_a_narrower_number()
    {
        using var database = Database(nameof(The_bytes_of_a_number_are_read_as_a_narrower_number));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.BinaryCast<int, short>(u.Id + 65536));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["1", "2", "3", "4", "5"], actual);
    }

    [OracleFact]
    public void The_bytes_of_a_number_that_does_not_fit_are_read_as_a_narrower_number()
    {
        using var database = Database(nameof(The_bytes_of_a_number_that_does_not_fit_are_read_as_a_narrower_number));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.BinaryCast<int, short>(u.Reputation - 65536));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["420", "380", "250", "90", "0"], actual);
    }

    [OracleFact]
    public void A_wider_number_is_read_as_itself()
    {
        using var database = Database(nameof(A_wider_number_is_read_as_itself));
        using var context = database.Context();

        var query = context.Users
            .OrderBy(u => u.Id)
            .Select(u => EF.Functions.BinaryCast<int, long>(u.Id + 65536));

        var expected = ReferenceForum.Query(context, query).Select(row => row[0]).ToArray();
        var actual = query.ToList().Select(number => number.ToString(CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(["65537", "65538", "65539", "65540", "65541"], actual);
    }

    private static string Hex(byte[]? bytes)
        => bytes is null ? "NULL" : Convert.ToHexString(bytes);
}
