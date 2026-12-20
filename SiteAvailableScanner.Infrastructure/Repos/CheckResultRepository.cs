using SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Infrastructure;

public class CheckResultRepository : ICheckResultRepository
{
    private readonly SqliteConnectionFactory _connections;

    public CheckResultRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public async Task<IReadOnlyList<CheckResult>> GetForPeriodAsync(
        Guid monitorId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        await using var connection = await _connections.OpenAsync(ct);
        await using var command = connection.CreateCommand();

        // [from, to)
        command.CommandText = """
                              SELECT id, status, checked_at_ticks, response_time_ticks, failure_reason
                              FROM check_results
                              WHERE monitor_id = @monitorId
                                AND checked_at_ticks >= @from
                                AND checked_at_ticks <  @to
                              ORDER BY checked_at_ticks
                              """;
        command.AddParam("@monitorId", monitorId);
        command.AddParam("@from", from.ToTicks());
        command.AddParam("@to", to.ToTicks());

        var results = new List<CheckResult>();

        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(CheckResult.Restore(
                id: reader.GetGuid(0),
                siteMonitorId: monitorId,
                status: (CheckStatus)reader.GetInt32(1),
                checkedAt: SqliteHelpers.FromTicks(reader.GetInt64(2)),
                responseTime: TimeSpan.FromTicks(reader.GetInt64(3)),
                failureReason: reader.IsDBNull(4) ? null : (FailureReason?)reader.GetInt32(4)));
        }

        return results;
    }
}