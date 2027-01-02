using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace RoyaClinic.Website.Services.Databases
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DatabaseProvider
    {
        SqlServer,
        PostgreSql
    }

    public sealed record DatabaseConnection(string Id, string Name, DatabaseProvider Provider, string ConnectionString)
    {
        /// <summary>The connection from the server's own configuration. It cannot be edited or deleted here.</summary>
        public bool IsFromConfiguration => Id == DatabaseConnectionStore.ConfigurationId;

        /// <summary>Server and database, without the user name or password.</summary>
        public string Target
        {
            get
            {
                if (Provider == DatabaseProvider.PostgreSql)
                {
                    var pg = new NpgsqlConnectionStringBuilder(ConnectionString);
                    return $"{pg.Host}:{pg.Port} / {pg.Database}";
                }
                var sql = new SqlConnectionStringBuilder(ConnectionString);
                return $"{sql.DataSource} / {sql.InitialCatalog}";
            }
        }

        public void Configure(DbContextOptionsBuilder options)
        {
            if (Provider == DatabaseProvider.PostgreSql)
            {
                options.UseNpgsql(ConnectionString);
            }
            else
            {
                options.UseSqlServer(ConnectionString);
            }
        }
    }

    /// <summary>
    /// The databases this installation knows about, and which one it uses. The choice has to be
    /// readable before any database is, so it lives in a file on this server. Connection strings
    /// in it are encrypted.
    /// </summary>
    public sealed class DatabaseConnectionStore
    {
        public const string ConfigurationId = "configuration";

        private readonly string _path;
        private readonly IDataProtector _protector;
        private readonly DatabaseConnection? _configured;
        private readonly object _lock = new();
        private StoreFile _file = new();
        private DateTime _readAt = DateTime.MinValue;

        public DatabaseConnectionStore(string path, IDataProtectionProvider protection, DatabaseConnection? configured)
        {
            _path = path;
            _protector = protection.CreateProtector("DatabaseConnections.v1");
            _configured = configured;
            if (Active == null)
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection is not configured. See docs/CONFIGURATION.md.");
            }
        }

        public DatabaseConnection Active
        {
            get
            {
                lock (_lock)
                {
                    Reload();
                    // A saved choice that cannot be found or read stops the app. Quietly falling back
                    // to another database would split the clinic's records between two places.
                    if (_file.ActiveId is null or ConfigurationId)
                    {
                        return _configured!;
                    }
                    var saved = _file.Connections.FirstOrDefault(c => c.Id == _file.ActiveId)
                        ?? throw new InvalidOperationException($"The active database in {_path} is missing.");
                    return Decrypt(saved);
                }
            }
        }

        /// <summary>
        /// Changes every time another database is activated. Sign-ins carry it, because user 5 in
        /// one database is a different person from user 5 in another.
        /// </summary>
        public string Stamp
        {
            get { lock (_lock) { Reload(); return _file.Stamp; } }
        }

        public IReadOnlyList<DatabaseConnection> All
        {
            get
            {
                lock (_lock)
                {
                    Reload();
                    var all = _file.Connections.Select(Decrypt).ToList();
                    if (_configured != null)
                    {
                        all.Insert(0, _configured);
                    }
                    return all;
                }
            }
        }

        public DatabaseConnection? Find(string id) => All.FirstOrDefault(c => c.Id == id);

        public void Save(DatabaseConnection connection) => Change(file =>
        {
            file.Connections.RemoveAll(c => c.Id == connection.Id);
            file.Connections.Add(new SavedConnection(
                connection.Id, connection.Name, connection.Provider, _protector.Protect(connection.ConnectionString)));
        });

        public void Delete(string id) => Change(file =>
        {
            if (file.ActiveId == id)
            {
                throw new InvalidOperationException("The active database cannot be deleted");
            }
            file.Connections.RemoveAll(c => c.Id == id);
        });

        public void Activate(string id) => Change(file =>
        {
            if (Find(id) == null)
            {
                throw new InvalidOperationException("Unknown database");
            }
            file.ActiveId = id;
            file.Stamp = Guid.NewGuid().ToString("N");
        });

        private DatabaseConnection Decrypt(SavedConnection saved)
        {
            try
            {
                return new DatabaseConnection(saved.Id, saved.Name, saved.Provider, _protector.Unprotect(saved.Secret));
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException(
                    $"The saved database connection '{saved.Name}' cannot be decrypted. Its key files are missing. See docs/CONFIGURATION.md.", ex);
            }
        }

        private void Change(Action<StoreFile> change)
        {
            lock (_lock)
            {
                Reload();
                var copy = JsonSerializer.Deserialize<StoreFile>(JsonSerializer.Serialize(_file))!;
                change(copy);

                // Write beside the file and swap, so a crash cannot leave half a file behind.
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var temporary = _path + ".tmp";
                File.WriteAllText(temporary, JsonSerializer.Serialize(copy, new JsonSerializerOptions { WriteIndented = true }));
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }
                File.Move(temporary, _path, overwrite: true);
                _file = copy;
                _readAt = File.GetLastWriteTimeUtc(_path);
            }
        }

        // Another process of the same site may have changed the file.
        private void Reload()
        {
            if (!File.Exists(_path))
            {
                _file = new StoreFile();
                _readAt = DateTime.MinValue;
                return;
            }
            var written = File.GetLastWriteTimeUtc(_path);
            if (written != _readAt)
            {
                _file = JsonSerializer.Deserialize<StoreFile>(File.ReadAllText(_path))
                    ?? throw new InvalidOperationException($"{_path} is not readable.");
                _readAt = written;
            }
        }

        private sealed class StoreFile
        {
            public string? ActiveId { get; set; }
            public string Stamp { get; set; } = "initial";
            public List<SavedConnection> Connections { get; set; } = new();
        }

        private sealed record SavedConnection(string Id, string Name, DatabaseProvider Provider, string Secret);
    }
}
