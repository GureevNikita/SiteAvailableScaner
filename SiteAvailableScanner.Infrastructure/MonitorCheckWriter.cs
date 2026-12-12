using Microsoft.Data.Sqlite;
using SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain.Entities;

namespace SiteAvailableScanner.Infrastructure;

public class MonitorCheckWriter(SqliteConnectionFactory connections) : IMonitorCheckWriter
{
    public async Task SaveAsync(
        SiteMonitor monitor,
        CheckResult result,
        CancellationToken ct = default)
    {
        if (result.SiteMonitorId != monitor.Id)
            throw new ArgumentException(
                "The result belongs to another monitor.", nameof(result));

        await using var connection = await connections.OpenAsync(ct);
        await using var transaction =
            (SqliteTransaction)await connection.BeginTransactionAsync(ct);

        await using (var insert = connection.CreateCommand())
        {
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO check_results
                    (id, monitor_id, status, checked_at_ticks,
                     response_time_ticks, failure_reason)
                VALUES
                    (@id, @monitorId, @status, @checkedAt,
                     @responseTime, @failureReason)
                """;
            insert.AddParam("@id", result.Id);
            insert.AddParam("@monitorId", result.SiteMonitorId);
            insert.AddParam("@status", (int)result.Status);
            insert.AddParam("@checkedAt", result.CheckedAt.ToTicks());
            insert.AddParam("@responseTime", result.ResponseTime.Ticks);
            insert.AddParam(
                "@failureReason",
                result.FailureReason is null
                    ? null
                    : (int)result.FailureReason.Value);
            await insert.ExecuteNonQueryAsync(ct);
        }

        var last = monitor.LastCheckResult;
        await using (var update = connection.CreateCommand())
        {
            update.Transaction = transaction;
            update.CommandText = """
                UPDATE site_monitors
                SET last_status = @status,
                    last_checked_at_ticks = @checkedAt,
                    last_response_time_ticks = @responseTime
                WHERE id = @monitorId AND user_id = @userId
                """;
            update.AddParam("@status", last is null ? null : (int)last.Status);
            update.AddParam("@checkedAt", last?.CheckedAt.ToTicks());
            update.AddParam("@responseTime", last?.ResponseTime.Ticks);
            update.AddParam("@monitorId", monitor.Id);
            update.AddParam("@userId", monitor.UserId);

            if (await update.ExecuteNonQueryAsync(ct) != 1)
                throw new InvalidOperationException(
                    $"Monitor {monitor.Id} was not found while saving a check.");
        }

        await transaction.CommitAsync(ct);
    }
}
