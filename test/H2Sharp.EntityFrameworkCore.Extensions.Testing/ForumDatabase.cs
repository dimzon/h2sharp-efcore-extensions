using H2Sharp.Data;
using H2Sharp.EntityFrameworkCore.Extensions.Testing.Model;
using H2Sharp.EntityFrameworkCore.Extensions.Testing.Seeding;
using H2Sharp.EntityFrameworkCore.Infrastructure;

namespace H2Sharp.EntityFrameworkCore.Extensions.Testing;

/// <summary>
/// A database of the forum, empty or filled, and the context over it.
/// </summary>
/// <remarks>
/// <para>
/// The database is in memory and belongs to the test alone: the name of it is the name of the
/// test plus a unique suffix, so even equally named methods in different test classes never see
/// each other's rows.
/// </para>
/// <para>
/// The schema is made by the provider, and the rows are put in by it too, so the model is
/// written once and every test works with the same tables.
/// </para>
/// </remarks>
public sealed class ForumDatabase : IDisposable
{
    private readonly H2DataSource _dataSource;
    private readonly DbContextOptions<ForumContext> _options;

    private ForumDatabase(H2DataSource dataSource, DbContextOptions<ForumContext> options)
    {
        _dataSource = dataSource;
        _options = options;
    }

    /// <summary>
    /// A database with the forum in it: the tables are made and the rows are put in.
    /// </summary>
    /// <param name="name">The name of the test: the database is named after it.</param>
    /// <param name="configure">Adds the extensions of the provider to the options.</param>
    /// <returns>The database.</returns>
    public static ForumDatabase Filled(string name, Action<H2DbContextOptionsBuilder>? configure = null)
    {
        var database = Empty(name, configure);

        using var context = database.Context();
        _ = context.Database.EnsureCreated();
        ForumSeeder.Fill(context);

        return database;
    }

    /// <summary>
    /// A database with the tables and without the rows.
    /// </summary>
    /// <param name="name">The name of the test: the database is named after it.</param>
    /// <param name="configure">Adds the extensions of the provider to the options.</param>
    /// <returns>The database.</returns>
    public static ForumDatabase Empty(string name, Action<H2DbContextOptionsBuilder>? configure = null)
    {
        var dataSource = new H2DataSourceBuilder(
            "Data Source=" + name + "_" + Guid.NewGuid().ToString("N") + ";Storage=Memory")
            .Build();

        var options = new DbContextOptionsBuilder<ForumContext>()
            .UseH2(dataSource, configure)
            .Options;

        return new ForumDatabase(dataSource, options);
    }

    /// <summary>
    /// A context over the database.
    /// </summary>
    /// <returns>The context.</returns>
    public ForumContext Context()
        => new(_options);

    /// <inheritdoc />
    public void Dispose()
        => _dataSource.Dispose();
}
