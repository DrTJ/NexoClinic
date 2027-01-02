namespace RoyaClinic.Website.Services.Databases
{
    /// <summary>
    /// "dotnet RoyaClinic.Website.dll prepare-database", run by the deploy scripts before the new
    /// version starts. It fills an empty database, and stops the deploy if tables are missing.
    /// </summary>
    public static class PrepareDatabaseCommand
    {
        public const string Name = "prepare-database";

        public static async Task<int> Run(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var setup = scope.ServiceProvider.GetRequiredService<DatabaseSetupService>();
            var database = services.GetRequiredService<DatabaseConnectionStore>().Active;
            Console.WriteLine($"Database: {database.Provider}, {database.Target}");

            var check = await setup.Check(database);
            if (check.State == DatabaseState.Empty)
            {
                await setup.CreateNew(database);
                Console.WriteLine("The database was empty. Its tables and lists were created.");
                check = await setup.Check(database);
            }
            else if (check.State != DatabaseState.Unreachable)
            {
                var upgrades = await setup.Upgrade(database);
                if (upgrades.Count > 0)
                {
                    Console.WriteLine($"Upgraded the database: {string.Join(", ", upgrades)}");
                }
                check = await setup.Check(database);
            }
            switch (check.State)
            {
                case DatabaseState.Ready:
                    Console.WriteLine("The database is ready.");
                    return 0;
                case DatabaseState.NoSuperAdmin:
                    Console.WriteLine("The database is ready, but nobody is super admin yet. Open /Account/Register now, before others can.");
                    return 0;
                default:
                    Console.Error.WriteLine($"The database cannot be used by this version: {check.State}. {check.Detail}");
                    return 1;
            }
        }
    }
}
