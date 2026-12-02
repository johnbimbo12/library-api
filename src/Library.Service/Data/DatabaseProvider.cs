namespace Library.Service.Data;

public enum DatabaseProvider
{
    Sqlite,
    Postgres,
}

public static class DatabaseProviderParser
{
    public static bool TryParse(string? value, out DatabaseProvider provider)
    {
        if (string.Equals(value, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            provider = DatabaseProvider.Sqlite;
            return true;
        }

        if (string.Equals(value, "Postgres", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "PostgreSQL", StringComparison.OrdinalIgnoreCase))
        {
            provider = DatabaseProvider.Postgres;
            return true;
        }

        provider = default;
        return false;
    }
}
