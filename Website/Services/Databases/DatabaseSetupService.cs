using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Services.Databases
{
    public enum DatabaseState
    {
        /// <summary>The server refused the connection.</summary>
        Unreachable,
        /// <summary>Connected, but there are no clinic tables yet.</summary>
        Empty,
        /// <summary>Some clinic tables or columns are missing.</summary>
        Incomplete,
        /// <summary>All tables exist, but nobody could sign in and manage it.</summary>
        NoSuperAdmin,
        Ready
    }

    public sealed record DatabaseCheck(DatabaseState State, string? Detail = null);

    /// <summary>Checks a database and fills an empty one, without touching the one in use.</summary>
    public class DatabaseSetupService
    {
        // What a new clinic needs before anyone can book or bill.
        private static readonly Type[] SetupData =
        {
            typeof(State), typeof(City), typeof(Gender), typeof(Clinic), typeof(ClinicBranch), typeof(Position),
            typeof(AppointmentStatus), typeof(NoShowReason), typeof(CommonCancellationReason), typeof(VisitType),
            typeof(BillStatus), typeof(PaymentMethod), typeof(Currency), typeof(GatewaySetting), typeof(PlatformSetting), typeof(Plan),
            // Without these, every clinic that is copied would be blocked.
            typeof(OnlinePayment), typeof(ClinicSubscription), typeof(DocumentType), typeof(RoomType),
            typeof(InsuranceType), typeof(Insurance), typeof(ComplementaryInsurance), typeof(NotificationTemplate),
            typeof(AspNetRole), typeof(Microsoft.AspNetCore.Identity.IdentityRoleClaim<int>)
        };

        private readonly DatabaseConnectionStore _store;
        private readonly ILogger<DatabaseSetupService> _logger;

        public DatabaseSetupService(DatabaseConnectionStore store, ILogger<DatabaseSetupService> logger)
        {
            _store = store;
            _logger = logger;
        }

        public async Task<DatabaseCheck> Check(DatabaseConnection connection)
        {
            await using var db = Open(connection);
            try
            {
                if (!await Creator(db).ExistsAsync())
                {
                    return new DatabaseCheck(DatabaseState.Empty);
                }
                await db.Database.OpenConnectionAsync();
            }
            catch (Exception ex) when (ex is DbException or InvalidOperationException or TimeoutException or System.Net.Sockets.SocketException)
            {
                _logger.LogWarning(ex, "Could not connect to database {Name}", connection.Name);
                return new DatabaseCheck(DatabaseState.Unreachable, ex.GetBaseException().Message);
            }

            var columns = await ReadColumns(db);
            var missing = new List<string>();
            var found = 0;
            foreach (var table in Tables(db))
            {
                if (!columns.TryGetValue(table.Name, out var existing))
                {
                    missing.Add(table.Name);
                    continue;
                }
                found++;
                missing.AddRange(table.Columns.Select(c => c.Name).Where(c => !existing.Contains(c)).Select(c => $"{table.Name}.{c}"));
            }

            if (found == 0)
                return new DatabaseCheck(DatabaseState.Empty);
            if (missing.Count > 0)
                return new DatabaseCheck(DatabaseState.Incomplete, string.Join(", ", missing.Take(10)) + (missing.Count > 10 ? " …" : ""));

            var hasSuperAdmin = await db.UserRoles.AnyAsync(ur =>
                db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == AuthorizationConstants.SuperAdminRole.ToUpper()));
            return new DatabaseCheck(hasSuperAdmin ? DatabaseState.Ready : DatabaseState.NoSuperAdmin);
        }

        /// <summary>
        /// Creates the tables in an empty database and copies data from the active one: either
        /// everything, or only the lists a new clinic needs plus the given user's account.
        /// All or nothing: if anything fails, the new database stays empty.
        /// </summary>
        public async Task<int> Prepare(DatabaseConnection connection, bool copyEverything, int userId)
        {
            var check = await Check(connection);
            if (check.State != DatabaseState.Empty)
                throw new InvalidOperationException("Only an empty database can be prepared");

            await using var source = Open(_store.Active);
            await using var target = Open(connection);
            target.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));

            await CreateDatabase(target);
            await using var transaction = await target.Database.BeginTransactionAsync();
            await CreateTables(target);
            var rows = await Copy(source, target, copyEverything, userId);
            MarkNew(target);
            await target.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Prepared database {Name} with {Rows} rows", connection.Name, rows);
            return rows;
        }

        /// <summary>
        /// For a new server: creates the tables in an empty database, and the lists that every
        /// clinic needs. The first visitor of /Account/Register then becomes the super admin.
        /// </summary>
        public async Task CreateNew(DatabaseConnection connection)
        {
            await using var target = Open(connection);
            await CreateDatabase(target);
            await using var transaction = await target.Database.BeginTransactionAsync();
            await CreateTables(target);
            await StartingLists.AddTo(target);
            MarkNew(target);
            await target.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        private static void MarkNew(ClinicDataContext target)
        {
            if (target.Database.IsNpgsql())
            {
                PostgreSqlUpgrades.MarkNew(target);
            }
        }

        /// <summary>Brings an older PostgreSQL database up to this version. SQL Server uses the numbered scripts.</summary>
        public async Task<IReadOnlyList<int>> Upgrade(DatabaseConnection connection)
        {
            if (connection.Provider != DatabaseProvider.PostgreSql)
            {
                return Array.Empty<int>();
            }
            await using var target = Open(connection);
            return await PostgreSqlUpgrades.Apply(target);
        }

        private static async Task CreateDatabase(ClinicDataContext target)
        {
            if (!await Creator(target).ExistsAsync())
                await Creator(target).CreateAsync();

            await target.Database.OpenConnectionAsync();
            if (target.Database.GetDbConnection() is NpgsqlConnection npgsql)
            {
                // The driver must know the type before the transaction that uses it starts.
                await Execute(target, "CREATE EXTENSION IF NOT EXISTS citext SCHEMA public");
                await npgsql.ReloadTypesAsync();
            }
        }

        private static async Task CreateTables(ClinicDataContext target)
        {
            foreach (var batch in Regex.Split(target.Database.GenerateCreateScript(), @"^GO\s*$", RegexOptions.Multiline))
            {
                if (!string.IsNullOrWhiteSpace(batch))
                    await Execute(target, batch);
            }
        }

        private async Task<int> Copy(ClinicDataContext source, ClinicDataContext target, bool everything, int userId)
        {
            await source.Database.OpenConnectionAsync();
            var sourceTables = Tables(source).ToDictionary(t => t.Name);
            var sourceColumns = await ReadColumns(source);
            var copied = new HashSet<string>();
            var later = new List<(Table Table, Column[] Key, Column[] Columns, List<object?[]> Rows)>();
            var total = 0;

            foreach (var table in InForeignKeyOrder(Tables(target)))
            {
                var isUser = table.Type == typeof(AspNetUser);
                var isUserRole = table.Type == typeof(Microsoft.AspNetCore.Identity.IdentityUserRole<int>);
                if (!everything && !isUser && !isUserRole && !SetupData.Contains(table.Type))
                    continue;
                // This says what was done to the source database, not to this one.
                if (table.Type == typeof(SchemaVersion))
                    continue;
                // An older source database may not have every table yet.
                if (!sourceTables.TryGetValue(table.Name, out var from) || !sourceColumns.ContainsKey(table.Name))
                    continue;

                var filter = everything ? null : isUser ? "Id" : isUserRole ? "UserId" : null;
                // References to rows that come later (or to the same table) are filled in afterwards.
                var postponed = table.Columns
                    .Where(c => c.IsNullable && c.References.Any(r => r == table.Name || !copied.Contains(r)))
                    .ToArray();
                var key = table.Columns.Where(c => c.IsKey).ToArray();
                var pending = new List<object?[]>();

                total += await CopyTable(source, target, from, table, filter, userId, postponed, key, pending);
                if (pending.Count > 0 && everything)
                    later.Add((table, key, postponed, pending));
                copied.Add(table.Name);
            }

            foreach (var (table, key, columns, rows) in later)
                await FillReferences(target, table, key, columns, rows);

            await ResetIdentities(target, copied);
            return total;
        }

        private static async Task<int> CopyTable(
            ClinicDataContext source, ClinicDataContext target, Table from, Table to,
            string? filterColumn, int userId, Column[] postponed, Column[] key, List<object?[]> pending)
        {
            var sourceSql = source.GetService<ISqlGenerationHelper>();
            var targetSql = target.GetService<ISqlGenerationHelper>();
            var columns = to.Columns.Select(c => (To: c, From: from.Columns.Single(f => f.Name == c.Name))).ToArray();

            await using var select = source.Database.GetDbConnection().CreateCommand();
            select.CommandTimeout = 600;
            select.CommandText =
                $"SELECT {string.Join(", ", columns.Select(c => sourceSql.DelimitIdentifier(c.From.Name)))} " +
                $"FROM {sourceSql.DelimitIdentifier(from.Name, from.Schema)}";
            if (filterColumn != null)
            {
                select.CommandText += $" WHERE {sourceSql.DelimitIdentifier(filterColumn)} = @user";
                var parameter = select.CreateParameter();
                parameter.ParameterName = "@user";
                parameter.Value = userId;
                select.Parameters.Add(parameter);
            }

            var table = targetSql.DelimitIdentifier(to.Name, to.Schema);
            var keepIdentity = target.Database.IsSqlServer() && to.Columns.Any(c => c.IsIdentity);
            if (keepIdentity)
                await Execute(target, $"SET IDENTITY_INSERT {table} ON");

            await using var insert = target.Database.GetDbConnection().CreateCommand();
            insert.Transaction = target.Database.CurrentTransaction!.GetDbTransaction();
            insert.CommandTimeout = 600;
            insert.CommandText =
                $"INSERT INTO {table} ({string.Join(", ", columns.Select(c => targetSql.DelimitIdentifier(c.To.Name)))}) " +
                $"VALUES ({string.Join(", ", columns.Select((_, i) => "@p" + i))})";

            var count = 0;
            await using (var reader = await select.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var values = new object?[columns.Length];
                    for (var i = 0; i < columns.Length; i++)
                        values[i] = reader.IsDBNull(i) ? null : columns[i].From.Mapping.GetDataReaderMethod().Invoke(reader, new object[] { i });

                    insert.Parameters.Clear();
                    for (var i = 0; i < columns.Length; i++)
                    {
                        var value = postponed.Contains(columns[i].To) ? null : values[i];
                        insert.Parameters.Add(columns[i].To.Mapping.CreateParameter(insert, "@p" + i, value, columns[i].To.IsNullable));
                    }
                    await insert.ExecuteNonQueryAsync();
                    count++;

                    object? Value(Column column) => values[Array.FindIndex(columns, c => c.To == column)];
                    if (postponed.Any(c => Value(c) != null))
                        pending.Add(key.Concat(postponed).Select(Value).ToArray());
                }
            }

            if (keepIdentity)
                await Execute(target, $"SET IDENTITY_INSERT {table} OFF");
            return count;
        }

        private static async Task FillReferences(
            ClinicDataContext target, Table table, Column[] key, Column[] columns, List<object?[]> rows)
        {
            var sql = target.GetService<ISqlGenerationHelper>();
            await using var update = target.Database.GetDbConnection().CreateCommand();
            update.Transaction = target.Database.CurrentTransaction!.GetDbTransaction();
            update.CommandText =
                $"UPDATE {sql.DelimitIdentifier(table.Name, table.Schema)} SET " +
                string.Join(", ", columns.Select((c, i) => $"{sql.DelimitIdentifier(c.Name)} = @p{key.Length + i}")) +
                " WHERE " + string.Join(" AND ", key.Select((c, i) => $"{sql.DelimitIdentifier(c.Name)} = @p{i}"));
            var all = key.Concat(columns).ToArray();
            foreach (var row in rows)
            {
                update.Parameters.Clear();
                for (var i = 0; i < all.Length; i++)
                    update.Parameters.Add(all[i].Mapping.CreateParameter(update, "@p" + i, row[i], all[i].IsNullable));
                await update.ExecuteNonQueryAsync();
            }
        }

        /// <summary>PostgreSQL does not move its counters when rows arrive with their own numbers.</summary>
        private static async Task ResetIdentities(ClinicDataContext target, HashSet<string> copied)
        {
            if (!target.Database.IsNpgsql())
                return;
            var sql = target.GetService<ISqlGenerationHelper>();
            foreach (var table in Tables(target).Where(t => copied.Contains(t.Name)))
            {
                foreach (var column in table.Columns.Where(c => c.IsIdentity))
                {
                    var name = sql.DelimitIdentifier(table.Name, table.Schema);
                    await Execute(target,
                        $"SELECT setval(pg_get_serial_sequence('{name}', '{column.Name}'), " +
                        $"COALESCE(MAX({sql.DelimitIdentifier(column.Name)}), 1), MAX({sql.DelimitIdentifier(column.Name)}) IS NOT NULL) FROM {name}");
                }
            }
        }

        private static async Task Execute(ClinicDataContext db, string sql)
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = sql;
            command.CommandTimeout = 600;
            await command.ExecuteNonQueryAsync();
        }

        private static ClinicDataContext Open(DatabaseConnection connection)
        {
            var options = new DbContextOptionsBuilder<ClinicDataContext>();
            connection.Configure(options);
            return new ClinicDataContext(options.Options);
        }

        private static IRelationalDatabaseCreator Creator(ClinicDataContext db) =>
            (IRelationalDatabaseCreator)db.GetService<IDatabaseCreator>();

        private static async Task<Dictionary<string, HashSet<string>>> ReadColumns(ClinicDataContext db)
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT TABLE_NAME, COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'dbo'";
            await using var reader = await command.ExecuteReaderAsync();
            var result = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            while (await reader.ReadAsync())
            {
                if (!result.TryGetValue(reader.GetString(0), out var columns))
                    result[reader.GetString(0)] = columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                columns.Add(reader.GetString(1));
            }
            return result;
        }

        private sealed record Column(
            string Name, RelationalTypeMapping Mapping, bool IsNullable, bool IsKey, bool IsIdentity, string[] References);

        private sealed record Table(string Name, string Schema, Type Type, Column[] Columns);

        private static List<Table> Tables(ClinicDataContext db) => db.Model.GetEntityTypes()
            .Where(e => e.GetTableName() != null && e.GetViewName() == null)
            .Select(e => new Table(e.GetTableName()!, e.GetSchema() ?? "dbo", e.ClrType, e.GetProperties()
                .Select(p => new Column(
                    p.GetColumnName(),
                    p.GetRelationalTypeMapping(),
                    p.IsNullable,
                    p.IsPrimaryKey(),
                    p.IsPrimaryKey() && p.ValueGenerated == ValueGenerated.OnAdd && !p.IsForeignKey()
                        && (p.ClrType == typeof(int) || p.ClrType == typeof(long)),
                    p.GetContainingForeignKeys().Select(fk => fk.PrincipalEntityType.GetTableName()!).ToArray()))
                .ToArray()))
            .ToList();

        /// <summary>Tables that others depend on come first. Optional references may point forward.</summary>
        private static IEnumerable<Table> InForeignKeyOrder(List<Table> tables)
        {
            var remaining = tables.OrderBy(t => t.Name).ToList();
            var done = new HashSet<string>();
            while (remaining.Count > 0)
            {
                bool Waits(Table t, Column c) => c.References.Any(r => r != t.Name && !done.Contains(r));
                var next = remaining.FirstOrDefault(t => !t.Columns.Any(c => Waits(t, c)))
                    ?? remaining.FirstOrDefault(t => !t.Columns.Any(c => !c.IsNullable && Waits(t, c)))
                    ?? throw new InvalidOperationException("The tables depend on each other in a circle");
                remaining.Remove(next);
                done.Add(next.Name);
                yield return next;
            }
        }
    }
}
