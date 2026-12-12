using Microsoft.Data.Sqlite;
namespace SiteAvailableScanner.Infrastructure;

internal static class SqliteHelpers
{
    public static SqliteParameter AddParam(this SqliteCommand command, string name, object? value)
        => command.Parameters.AddWithValue(name, value ?? DBNull.Value);

    public static long ToTicks(this DateTimeOffset value) => value.UtcTicks;

    public static DateTimeOffset FromTicks(long ticks) => new(ticks, TimeSpan.Zero);
}