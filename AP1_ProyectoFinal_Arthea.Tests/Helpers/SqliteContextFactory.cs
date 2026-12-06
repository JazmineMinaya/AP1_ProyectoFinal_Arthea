using AP1_ProyectoFinal_Arthea.Context;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AP1_ProyectoFinal_Arthea.Tests.Helpers;

public sealed class SqliteContextFactory : IDbContextFactory<Contexto>, IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<Contexto> _options;

    public SqliteContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<Contexto>()
            .UseSqlite(_connection)
            .Options;

        using var context = new Contexto(_options);
        context.Database.EnsureCreated();
    }

    public Contexto CreateDbContext() => new(_options);

    public Task<Contexto> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new Contexto(_options));

    public async ValueTask DisposeAsync()
    {
        await _connection.CloseAsync();
        await _connection.DisposeAsync();
    }
}