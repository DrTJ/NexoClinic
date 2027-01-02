using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services.Databases
{
    /// <summary>
    /// Brings an older PostgreSQL database up to this version. Each change of the tables needs a
    /// file here named like 023_Something.sql, next to the SQL Server script with the same number.
    /// </summary>
    public static class PostgreSqlUpgrades
    {
        // Set in the project file, so the name does not depend on how folders are turned into names.
        private const string Folder = "PostgreSqlUpgrades/";

        // The first version that could be installed on PostgreSQL by the deploy scripts.
        private const int FirstVersion = 22;

        private static readonly (int Version, string Resource)[] Files = Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(name => name.StartsWith(Folder))
            .Select(name => (Version: int.Parse(name[Folder.Length..].Split('_')[0]), Resource: name))
            .OrderBy(f => f.Version).ToArray();

        public static int Latest => Files.Length == 0 ? FirstVersion : Files[^1].Version;

        /// <summary>For a database that was just created with all of today's tables.</summary>
        public static void MarkNew(ClinicDataContext db) =>
            db.SchemaVersions.Add(new SchemaVersion { Version = Latest, AppliedAt = DateTime.UtcNow });

        /// <summary>Runs what this database has not had yet. All or nothing.</summary>
        public static async Task<List<int>> Apply(ClinicDataContext db)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            // Two deploys at once must not both upgrade.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(727201)");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TABLE IF NOT EXISTS dbo.\"SchemaVersions\" (\"Version\" integer NOT NULL CONSTRAINT \"PK_SchemaVersions\" PRIMARY KEY, \"AppliedAt\" timestamp without time zone NOT NULL)");
            var current = await db.SchemaVersions.MaxAsync(v => (int?)v.Version) ?? FirstVersion;
            var applied = new List<int>();
            foreach (var (version, resource) in Files.Where(f => f.Version > current))
            {
                using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)!);
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.Transaction = Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(transaction);
                command.CommandText = await reader.ReadToEndAsync();
                command.CommandTimeout = 600;
                await command.ExecuteNonQueryAsync();
                db.SchemaVersions.Add(new SchemaVersion { Version = version, AppliedAt = DateTime.UtcNow });
                applied.Add(version);
            }
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return applied;
        }
    }
}
