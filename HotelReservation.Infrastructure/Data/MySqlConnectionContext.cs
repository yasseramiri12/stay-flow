using System.Data;
using HotelReservation.Application.Abstractions;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Data;

public sealed class MySqlConnectionContext : IUnitOfWork, IAsyncDisposable, IDisposable
{
    private readonly string _connectionString;
    private MySqlConnection? _connection;
    private MySqlTransaction? _transaction;

    public MySqlConnectionContext(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("La chaîne de connexion MySQL est obligatoire.", nameof(connectionString));

        _connectionString = connectionString;
    }

    public bool HasActiveTransaction => _transaction is not null;

    public async Task<MySqlCommand> CreateCommandAsync(string sql, CancellationToken ct = default)
    {
        var connection = await GetOpenConnectionAsync(ct);
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = _transaction;
        return command;
    }

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is not null)
            return;

        var connection = await GetOpenConnectionAsync(ct);
        _transaction = await connection.BeginTransactionAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_transaction is null)
            return;

        await _transaction.CommitAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction is null)
            return;

        await _transaction.RollbackAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    private async Task<MySqlConnection> GetOpenConnectionAsync(CancellationToken ct)
    {
        if (_connection is null)
        {
            _connection = new MySqlConnection(_connectionString);
        }

        if (_connection.State != ConnectionState.Open)
        {
            await _connection.OpenAsync(ct);
        }

        return _connection;
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _connection?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }
}
