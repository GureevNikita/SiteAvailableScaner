namespace SiteAvailableScanner.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(SqliteConnectionFactory factory, CancellationToken ct = default)
    {
        await using var connection = await factory.OpenAsync(ct);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            CREATE TABLE IF NOT EXISTS users (
                id       TEXT PRIMARY KEY,
                username TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS user_emails (
                user_id TEXT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                email   TEXT NOT NULL,
                PRIMARY KEY (user_id, email)
            );

            CREATE TABLE IF NOT EXISTS site_monitors (
                id                            TEXT PRIMARY KEY,
                user_id                       TEXT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                name                          TEXT NOT NULL,
                url                           TEXT NOT NULL,
                check_interval_ticks          INTEGER NOT NULL,
                timeout_ticks                 INTEGER NOT NULL,
                slow_response_threshold_ticks INTEGER NOT NULL,
                is_paused                     INTEGER NOT NULL DEFAULT 0,
                last_status                   INTEGER NULL,
                last_checked_at_ticks         INTEGER NULL,
                last_response_time_ticks      INTEGER NULL
            );

            CREATE INDEX IF NOT EXISTS ix_site_monitors_user ON site_monitors(user_id);
            CREATE INDEX IF NOT EXISTS ix_site_monitors_due  ON site_monitors(is_paused, last_checked_at_ticks);

            CREATE TABLE IF NOT EXISTS site_monitor_status_codes (
                monitor_id TEXT NOT NULL REFERENCES site_monitors(id) ON DELETE CASCADE,
                code       INTEGER NOT NULL,
                PRIMARY KEY (monitor_id, code)
            );

            CREATE TABLE IF NOT EXISTS site_monitor_transitions (
                monitor_id  TEXT NOT NULL REFERENCES site_monitors(id) ON DELETE CASCADE,
                from_status INTEGER NOT NULL,
                to_status   INTEGER NOT NULL,
                PRIMARY KEY (monitor_id, from_status, to_status)
            );

            CREATE TABLE IF NOT EXISTS check_results (
                id                  TEXT PRIMARY KEY,
                monitor_id          TEXT NOT NULL REFERENCES site_monitors(id) ON DELETE CASCADE,
                status              INTEGER NOT NULL,
                checked_at_ticks    INTEGER NOT NULL,
                response_time_ticks INTEGER NOT NULL,
                failure_reason      INTEGER NULL
            );

            CREATE INDEX IF NOT EXISTS ix_check_results_monitor_time
                ON check_results(monitor_id, checked_at_ticks);
            """;

        await command.ExecuteNonQueryAsync(ct);
    }
}
