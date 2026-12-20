using Microsoft.Data.Sqlite;
using SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Infrastructure;

public class UserRepository : IUserRepository
{
    private readonly SqliteConnectionFactory _connections;

    public UserRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public async Task<User?> GetUserByIdAsync(Guid id, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT u.username, e.email
            FROM users u
            LEFT JOIN user_emails e ON e.user_id = u.id
            WHERE u.id = @id
            """;
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync(ct);

        string? username = null;
        var emails = new List<EmailAddress>();

        while (await reader.ReadAsync(ct))
        {
            username ??= reader.GetString(0);

            if (await reader.IsDBNullAsync(1, ct))
                continue;

            var rawEmail = reader.GetString(1);
            var email = EmailAddress.Create(rawEmail);

            if (email.IsFailure)
                throw new InvalidOperationException(
                    $"Corrupted data: invalid email '{rawEmail}' for user {id}.");

            emails.Add(email.Value);
        }

        return username is null ? null : User.Restore(id, username, emails);
    }
    

    public async Task AddAsync(User user, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await connection.BeginTransactionAsync(ct);

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = tx;
            command.CommandText = "INSERT INTO users (id, username) VALUES (@id, @username)";
            command.Parameters.AddWithValue("@id", user.Id);
            command.Parameters.AddWithValue("@username", user.Username);
            await command.ExecuteNonQueryAsync(ct);
        }

        await InsertEmailsAsync(connection, tx, user, ct);

        await tx.CommitAsync(ct);
    }

    public async Task UpdateAsync(User user, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await connection.BeginTransactionAsync(ct);

        await using (var update = connection.CreateCommand())
        {
            update.Transaction = tx;
            update.CommandText = "UPDATE users SET username = @username WHERE id = @id";
            update.Parameters.AddWithValue("@id", user.Id);
            update.Parameters.AddWithValue("@username", user.Username);

            var affected = await update.ExecuteNonQueryAsync(ct);
            if (affected == 0)
                throw new InvalidOperationException($"User {user.Id} not found.");
        }

        // полностью заменяем набор email-ов
        await using (var delete = connection.CreateCommand())
        {
            delete.Transaction = tx;
            delete.CommandText = "DELETE FROM user_emails WHERE user_id = @id";
            delete.Parameters.AddWithValue("@id", user.Id);
            await delete.ExecuteNonQueryAsync(ct);
        }

        await InsertEmailsAsync(connection, tx, user, ct);

        await tx.CommitAsync(ct);
    }

    private static async Task InsertEmailsAsync(
        SqliteConnection connection, SqliteTransaction tx, User user, CancellationToken ct)
    {
        if (user.Emails.Count == 0)
            return;

        await using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = "INSERT INTO user_emails (user_id, email) VALUES (@userId, @email)";
        command.Parameters.AddWithValue("@userId", user.Id);
        var emailParam = command.Parameters.Add("@email", SqliteType.Text);

        foreach (var email in user.Emails)
        {
            emailParam.Value = email.Value;
            await command.ExecuteNonQueryAsync(ct);
        }
    }
    
    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, username FROM users ORDER BY username";
        var ids = new List<Guid>();
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
                ids.Add(Guid.Parse(reader.GetString(0)));
        }
        var users = new List<User>();
        foreach (var id in ids)
        {
            var user = await GetUserByIdAsync(id, ct);
            if (user is not null) users.Add(user);
        }
        return users;
    }
    
    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM users WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);
        await command.ExecuteNonQueryAsync(ct);
    }
}

// на старте приложения инициализация двух таблиц в БД
// await using (var connection = await factory.OpenAsync(CancellationToken.None))
// await using (var cmd = connection.CreateCommand())
// {
//     cmd.CommandText = """
// CREATE TABLE IF NOT EXISTS site_monitors (
//     id                           TEXT PRIMARY KEY,
//     user_id                      TEXT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
//     name                         TEXT NOT NULL,
//     url                          TEXT NOT NULL,
//     check_interval_ticks         INTEGER NOT NULL,
//     timeout_ticks                INTEGER NOT NULL,
//     slow_response_threshold_ticks INTEGER NOT NULL,   -- HealthPolicy.SlowResponseThreshold
// is_paused                    INTEGER NOT NULL DEFAULT 0,
//
// -- LastCheckSnapshot (все три NULL, пока проверок не было)
// last_status                  INTEGER NULL,
//     last_checked_at_ticks        INTEGER NULL,
//     last_response_time_ticks     INTEGER NULL
//     );
//
// CREATE INDEX IF NOT EXISTS ix_site_monitors_user ON site_monitors(user_id);
// CREATE INDEX IF NOT EXISTS ix_site_monitors_due  ON site_monitors(is_paused, last_checked_at_ticks);
//
// -- HealthPolicy.ExpectedStatusCodes
// CREATE TABLE IF NOT EXISTS site_monitor_status_codes (
//     monitor_id TEXT NOT NULL REFERENCES site_monitors(id) ON DELETE CASCADE,
//     code       INTEGER NOT NULL,
//     PRIMARY KEY (monitor_id, code)
//     );
//
// -- NotifiableStatusTransitions
// CREATE TABLE IF NOT EXISTS site_monitor_transitions (
//     monitor_id  TEXT NOT NULL REFERENCES site_monitors(id) ON DELETE CASCADE,
//     from_status INTEGER NOT NULL,
//     to_status   INTEGER NOT NULL,
//     PRIMARY KEY (monitor_id, from_status, to_status)
//     );
//
// CREATE TABLE IF NOT EXISTS check_results (
//     id                  TEXT PRIMARY KEY,
//     monitor_id          TEXT NOT NULL REFERENCES site_monitors(id) ON DELETE CASCADE,
//     status              INTEGER NOT NULL,
//     checked_at_ticks    INTEGER NOT NULL,
//     response_time_ticks INTEGER NOT NULL,
//     failure_reason      INTEGER NULL
//     );
//
// CREATE INDEX IF NOT EXISTS ix_check_results_monitor_time
// ON check_results(monitor_id, checked_at_ticks);
//
// CREATE TABLE IF NOT EXISTS users (
// id       TEXT PRIMARY KEY,
//     username TEXT NOT NULL
//     );
//
// CREATE TABLE IF NOT EXISTS user_emails (
//     user_id TEXT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
//     email   TEXT NOT NULL,
//     PRIMARY KEY (user_id, email)
//     );
// """;
//     await cmd.ExecuteNonQueryAsync();
// }