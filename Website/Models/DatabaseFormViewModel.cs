using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using Npgsql;
using RoyaClinic.Website.Services.Databases;

namespace RoyaClinic.Website.Models
{
    public class DatabaseFormViewModel
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "نام را وارد کنید"), StringLength(100)]
        public string Name { get; set; } = "";

        public DatabaseProvider Provider { get; set; }

        [Required(ErrorMessage = "آدرس سرور را وارد کنید"), StringLength(255)]
        public string Host { get; set; } = "";

        [Range(1, 65535, ErrorMessage = "پورت باید بین ۱ و ۶۵۵۳۵ باشد")]
        public int? Port { get; set; }

        [Required(ErrorMessage = "نام پایگاه داده را وارد کنید"), StringLength(128)]
        public string Database { get; set; } = "";

        [Required(ErrorMessage = "نام کاربری را وارد کنید"), StringLength(128)]
        public string Username { get; set; } = "";

        /// <summary>Empty when editing keeps the saved password. The saved one is never sent to the browser.</summary>
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        public bool Encrypt { get; set; } = true;

        public bool TrustServerCertificate { get; set; }

        public DatabaseConnection ToConnection(DatabaseConnection? existing)
        {
            var id = existing?.Id ?? Guid.NewGuid().ToString("N");
            if (Provider == DatabaseProvider.PostgreSql)
            {
                var pg = new NpgsqlConnectionStringBuilder
                {
                    Host = Host.Trim(),
                    Port = Port ?? NpgsqlConnection.DefaultPort,
                    Database = Database.Trim(),
                    Username = Username.Trim(),
                    Password = Password ?? SavedPassword(existing),
                    SslMode = !Encrypt ? SslMode.Prefer : TrustServerCertificate ? SslMode.Require : SslMode.VerifyFull,
                    Timeout = 10
                };
                return new DatabaseConnection(id, Name.Trim(), Provider, pg.ConnectionString);
            }

            var sql = new SqlConnectionStringBuilder
            {
                DataSource = Port.HasValue ? $"{Host.Trim()},{Port}" : Host.Trim(),
                InitialCatalog = Database.Trim(),
                UserID = Username.Trim(),
                Password = Password ?? SavedPassword(existing) ?? "",
                Encrypt = Encrypt ? SqlConnectionEncryptOption.Mandatory : SqlConnectionEncryptOption.Optional,
                TrustServerCertificate = TrustServerCertificate,
                MultipleActiveResultSets = true,
                ConnectTimeout = 10
            };
            return new DatabaseConnection(id, Name.Trim(), Provider, sql.ConnectionString);
        }

        public static DatabaseFormViewModel From(DatabaseConnection connection)
        {
            var form = new DatabaseFormViewModel { Id = connection.Id, Name = connection.Name, Provider = connection.Provider };
            if (connection.Provider == DatabaseProvider.PostgreSql)
            {
                var pg = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
                (form.Host, form.Port, form.Database, form.Username) = (pg.Host ?? "", pg.Port, pg.Database ?? "", pg.Username ?? "");
                form.Encrypt = pg.SslMode >= SslMode.Require;
                form.TrustServerCertificate = pg.SslMode == SslMode.Require;
                return form;
            }

            var sql = new SqlConnectionStringBuilder(connection.ConnectionString);
            var comma = sql.DataSource.LastIndexOf(',');
            form.Host = comma > 0 ? sql.DataSource[..comma] : sql.DataSource;
            form.Port = comma > 0 && int.TryParse(sql.DataSource[(comma + 1)..], out var port) ? port : null;
            (form.Database, form.Username) = (sql.InitialCatalog, sql.UserID);
            form.Encrypt = sql.Encrypt != SqlConnectionEncryptOption.Optional;
            form.TrustServerCertificate = sql.TrustServerCertificate;
            return form;
        }

        private static string? SavedPassword(DatabaseConnection? existing) => existing?.Provider switch
        {
            DatabaseProvider.PostgreSql => new NpgsqlConnectionStringBuilder(existing.ConnectionString).Password,
            DatabaseProvider.SqlServer => new SqlConnectionStringBuilder(existing.ConnectionString).Password,
            _ => null
        };
    }
}
