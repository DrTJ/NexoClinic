using RoyaClinic.Website.Services.Databases;

namespace RoyaClinic.Website.Helpers
{
    public static class DatabaseDisplay
    {
        public static string Provider(DatabaseProvider provider) =>
            provider == DatabaseProvider.PostgreSql ? "PostgreSQL" : "SQL Server";
    }
}
