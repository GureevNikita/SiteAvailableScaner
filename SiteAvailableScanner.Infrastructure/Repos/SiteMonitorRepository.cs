using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Infrastructure;
using Microsoft.Data.Sqlite;
using SiteAvailableScanner.Application;
using System.Globalization;

public class SiteMonitorRepository : ISiteMonitorRepository
{
    private const string SelectSql = """
        SELECT m.id,                            -- 0
               m.user_id,                       -- 1
               m.name,                          -- 2
               m.url,                           -- 3
               m.check_interval_ticks,          -- 4
               m.timeout_ticks,                 -- 5
               m.slow_response_threshold_ticks, -- 6
               m.is_paused,                     -- 7
               m.last_status,                   -- 8
               m.last_checked_at_ticks,         -- 9
               m.last_response_time_ticks,      -- 10
               (SELECT group_concat(c.code)
                  FROM site_monitor_status_codes c
                 WHERE c.monitor_id = m.id),    -- 11: "200,301"
               (SELECT group_concat(t.from_status || ':' || t.to_status)
                  FROM site_monitor_transitions t
                 WHERE t.monitor_id = m.id)     -- 12: "0:1,1:0"
        FROM site_monitors m
        """;

    private readonly SqliteConnectionFactory _connections;

    public SiteMonitorRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public async Task<SiteMonitor?> GetByIdAsync(Guid ownerId, Guid monitorId, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var command = connection.CreateCommand();

        command.CommandText = SelectSql + """

            WHERE m.id = @id AND m.user_id = @ownerId
            """;
        command.AddParam("@id", monitorId);
        command.AddParam("@ownerId", ownerId);

        var monitors = await ReadMonitorsAsync(command, ct);
        return monitors.FirstOrDefault();
    }

    public async Task<IReadOnlyList<SiteMonitor>> GetSiteMonitorsListByOwnerAsync(
        Guid ownerId, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var command = connection.CreateCommand();

        command.CommandText = SelectSql + """

            WHERE m.user_id = @ownerId
            ORDER BY m.name, m.id
            """;
        command.AddParam("@ownerId", ownerId);

        return await ReadMonitorsAsync(command, ct);
    }

    public async Task<IReadOnlyList<SiteMonitor>> GetDueForCheckAsync(
        DateTimeOffset now, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var command = connection.CreateCommand();

        command.CommandText = SelectSql + """

            WHERE m.is_paused = 0
              AND (m.last_checked_at_ticks IS NULL
                   OR m.last_checked_at_ticks + m.check_interval_ticks <= @nowTicks)
            ORDER BY m.id
            """;
        command.AddParam("@nowTicks", now.ToTicks());

        return await ReadMonitorsAsync(command, ct);
    }

    public async Task AddAsync(SiteMonitor monitor, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await connection.BeginTransactionAsync(ct);

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = tx;
            command.CommandText = """
                INSERT INTO site_monitors (
                    id, user_id, name, url,
                    check_interval_ticks, timeout_ticks, slow_response_threshold_ticks,
                    is_paused,
                    last_status, last_checked_at_ticks, last_response_time_ticks)
                VALUES (
                    @id, @userId, @name, @url,
                    @intervalTicks, @timeoutTicks, @slowTicks,
                    @isPaused,
                    @lastStatus, @lastCheckedAt, @lastResponseTime)
                """;
            BindMonitor(command, monitor);
            await command.ExecuteNonQueryAsync(ct);
        }

        await InsertStatusCodesAsync(connection, tx, monitor, ct);
        await InsertTransitionsAsync(connection, tx, monitor, ct);

        await tx.CommitAsync(ct);
    }

    public async Task UpdateAsync(SiteMonitor monitor, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await connection.BeginTransactionAsync(ct);

        await using (var update = connection.CreateCommand())
        {
            update.Transaction = tx;
            update.CommandText = """
                UPDATE site_monitors SET
                    name                          = @name,
                    url                           = @url,
                    check_interval_ticks          = @intervalTicks,
                    timeout_ticks                 = @timeoutTicks,
                    slow_response_threshold_ticks = @slowTicks,
                    is_paused                     = @isPaused,
                    last_status                   = @lastStatus,
                    last_checked_at_ticks         = @lastCheckedAt,
                    last_response_time_ticks      = @lastResponseTime
                WHERE id = @id AND user_id = @userId
                """;
            BindMonitor(update, monitor);

            var affected = await update.ExecuteNonQueryAsync(ct);
            if (affected == 0)
                throw new InvalidOperationException(
                    $"Monitor {monitor.Id} of user {monitor.UserId} not found.");
        }
        
        await DeleteChildrenAsync(connection, tx, "site_monitor_status_codes", monitor.Id, ct);
        await DeleteChildrenAsync(connection, tx, "site_monitor_transitions", monitor.Id, ct);

        await InsertStatusCodesAsync(connection, tx, monitor, ct);
        await InsertTransitionsAsync(connection, tx, monitor, ct);

        await tx.CommitAsync(ct);
    }

    public async Task DeleteAsync(SiteMonitor monitor, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        
        command.CommandText = "DELETE FROM site_monitors WHERE id = @id AND user_id = @userId";
        command.AddParam("@id", monitor.Id);
        command.AddParam("@userId", monitor.UserId);

        await command.ExecuteNonQueryAsync(ct); // идемпотентно: «не найден» не ошибка
    }


    private static void BindMonitor(SqliteCommand command, SiteMonitor monitor)
    {
        var last = monitor.LastCheckResult;

        command.AddParam("@id", monitor.Id);
        command.AddParam("@userId", monitor.UserId);
        command.AddParam("@name", monitor.Name);
        command.AddParam("@url", monitor.Url.AbsoluteUri);
        command.AddParam("@intervalTicks", monitor.CheckInterval.Ticks);
        command.AddParam("@timeoutTicks", monitor.Timeout.Ticks);
        command.AddParam("@slowTicks", monitor.HealthPolicy.SlowResponseThreshold.Ticks);
        command.AddParam("@isPaused", monitor.IsPaused);

        command.AddParam("@lastStatus", last is null ? null : (int)last.Status);
        command.AddParam("@lastCheckedAt", last?.CheckedAt.ToTicks());
        command.AddParam("@lastResponseTime", last?.ResponseTime.Ticks);
    }

    private static async Task DeleteChildrenAsync(
        SqliteConnection connection, SqliteTransaction tx, string table, Guid monitorId, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = $"DELETE FROM {table} WHERE monitor_id = @id";
        command.AddParam("@id", monitorId);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertStatusCodesAsync(
        SqliteConnection connection, SqliteTransaction tx, SiteMonitor monitor, CancellationToken ct)
    {
        var codes = monitor.HealthPolicy.ExpectedStatusCodes;
        if (codes.Count == 0)
            return;

        await using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText =
            "INSERT INTO site_monitor_status_codes (monitor_id, code) VALUES (@monitorId, @code)";
        command.AddParam("@monitorId", monitor.Id);
        var codeParam = command.Parameters.Add("@code", SqliteType.Integer);

        foreach (var code in codes)
        {
            codeParam.Value = code;
            await command.ExecuteNonQueryAsync(ct);
        }
    }

    private static async Task InsertTransitionsAsync(
        SqliteConnection connection, SqliteTransaction tx, SiteMonitor monitor, CancellationToken ct)
    {
        if (monitor.NotifiableStatusTransitions.Count == 0)
            return;

        await using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = """
            INSERT INTO site_monitor_transitions (monitor_id, from_status, to_status)
            VALUES (@monitorId, @from, @to)
            """;
        command.AddParam("@monitorId", monitor.Id);
        var fromParam = command.Parameters.Add("@from", SqliteType.Integer);
        var toParam = command.Parameters.Add("@to", SqliteType.Integer);

        foreach (var transition in monitor.NotifiableStatusTransitions)
        {
            fromParam.Value = (int)transition.From;
            toParam.Value = (int)transition.To;
            await command.ExecuteNonQueryAsync(ct);
        }
    }


    private static async Task<List<SiteMonitor>> ReadMonitorsAsync(
        SqliteCommand command, CancellationToken ct)
    {
        var monitors = new List<SiteMonitor>();

        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            monitors.Add(ReadMonitor(reader));

        return monitors;
    }

    private static SiteMonitor ReadMonitor(SqliteDataReader reader)
    {
        var id = reader.GetGuid(0);

        LastCheckSnapshot? last = null;
        if (!reader.IsDBNull(8))
        {
            last = new LastCheckSnapshot(
                (CheckStatus)reader.GetInt32(8),
                SqliteHelpers.FromTicks(reader.GetInt64(9)),
                TimeSpan.FromTicks(reader.GetInt64(10)));
        }

        var policy = ParseHealthPolicy(
            id,
            TimeSpan.FromTicks(reader.GetInt64(6)),
            reader.IsDBNull(11) ? null : reader.GetString(11));

        var transitions = ParseTransitions(
            id,
            reader.IsDBNull(12) ? null : reader.GetString(12));

        return SiteMonitor.Restore(
            id: id,
            userId: reader.GetGuid(1),
            name: reader.GetString(2),
            url: new Uri(reader.GetString(3), UriKind.Absolute),
            checkInterval: TimeSpan.FromTicks(reader.GetInt64(4)),
            timeout: TimeSpan.FromTicks(reader.GetInt64(5)),
            healthPolicy: policy,
            notifiableStatusTransitions: transitions,
            isPaused: reader.GetBoolean(7),
            lastCheckResult: last);
    }

    private static HealthPolicy ParseHealthPolicy(Guid monitorId, TimeSpan slowThreshold, string? codesCsv)
    {
        var codes = string.IsNullOrEmpty(codesCsv)
            ? []
            : codesCsv.Split(',').Select(c => int.Parse(c, CultureInfo.InvariantCulture)).ToList();

        var result = HealthPolicy.Create(slowThreshold, codes);
        if (result.IsFailure)
            throw new InvalidOperationException(
                $"Corrupted data: invalid health policy for monitor {monitorId} ({result.Error}).");

        return result.Value;
    }

    private static List<StatusTransition> ParseTransitions(Guid monitorId, string? csv)
    {
        var transitions = new List<StatusTransition>();
        if (string.IsNullOrEmpty(csv))
            return transitions;

        foreach (var pair in csv.Split(','))
        {
            var parts = pair.Split(':');
            var from = (CheckStatus)int.Parse(parts[0], CultureInfo.InvariantCulture);
            var to = (CheckStatus)int.Parse(parts[1], CultureInfo.InvariantCulture);

            var result = StatusTransition.Create(from, to);
            if (result.IsFailure)
                throw new InvalidOperationException(
                    $"Corrupted data: invalid transition {from}->{to} for monitor {monitorId}.");

            transitions.Add(result.Value);
        }

        return transitions;
    }
}