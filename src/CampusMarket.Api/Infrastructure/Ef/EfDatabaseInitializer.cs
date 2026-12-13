using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>Applies EF Core migrations when the SQLite provider starts.</summary>
internal sealed class EfDatabaseInitializer : IHostedService
{
    private static readonly string[] CoreTables = ["Listings", "Members", "Reservations"];
    private static readonly string[] IdentityTables =
    [
        "AspNetUsers", "AspNetRoles", "AspNetUserClaims", "AspNetUserLogins",
        "AspNetUserRoles", "AspNetUserTokens", "AspNetRoleClaims"
    ];
    private static readonly IReadOnlyDictionary<string, string[]> RequiredColumns =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Listings"] = ["Id", "SellerId", "Title", "Category", "Condition", "AskingPrice", "OriginalPrice", "AgeInMonths", "Status", "SoldPrice", "Version"],
            ["Members"] = ["Id", "Name", "Email"],
            ["Reservations"] = ["Id", "ListingId", "BuyerId", "CreatedAt", "ExpiresAt", "Status"],
            ["AspNetUsers"] = ["Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "PasswordHash"],
            ["AspNetRoles"] = ["Id", "Name", "NormalizedName"],
            ["AspNetUserClaims"] = ["Id", "UserId", "ClaimType", "ClaimValue"],
            ["AspNetUserLogins"] = ["LoginProvider", "ProviderKey", "UserId"],
            ["AspNetUserRoles"] = ["UserId", "RoleId"],
            ["AspNetUserTokens"] = ["UserId", "LoginProvider", "Name", "Value"],
            ["AspNetRoleClaims"] = ["Id", "RoleId", "ClaimType", "ClaimValue"],
            ["Messages"] = ["Id", "ListingId", "SenderId", "RecipientId", "Body", "SentAt"],
            ["Offers"] = ["Id", "ListingId", "BuyerId", "SellerId", "Amount", "CounterAmount", "Status", "CreatedAt", "UpdatedAt"]
        };

    private readonly IServiceScopeFactory _scopeFactory;

    public EfDatabaseInitializer(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await AdoptExistingSchemaAsync(database, cancellationToken);
        await database.Database.MigrateAsync(cancellationToken);
    }

    private static async Task AdoptExistingSchemaAsync(AppDbContext database, CancellationToken cancellationToken)
    {
        var connection = database.Database.GetDbConnection();
        await database.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var tables = await ReadTableNamesAsync(connection, cancellationToken);
            if (tables.Contains("__EFMigrationsHistory"))
                return;

            if (!CoreTables.All(tables.Contains))
            {
                if (CoreTables.Any(tables.Contains))
                    throw new InvalidOperationException(
                        "The SQLite file contains a partial CampusMarket schema. Restore a backup or " +
                        "complete the previous schema setup before applying EF Core migrations.");

                return;
            }

            if (IdentityTables.Any(tables.Contains) && !IdentityTables.All(tables.Contains))
                throw new InvalidOperationException(
                    "The SQLite file contains an incomplete Identity schema. Restore a backup or " +
                    "complete the previous schema setup before applying EF Core migrations.");

            var existingSchemaTables = CoreTables.Concat(IdentityTables.Where(tables.Contains)).ToList();
            if (tables.Contains("Messages"))
                existingSchemaTables.Add("Messages");
            if (tables.Contains("Offers"))
                existingSchemaTables.Add("Offers");

            foreach (var tableName in existingSchemaTables)
            {
                foreach (var columnName in RequiredColumns[tableName])
                {
                    if (!await HasColumnAsync(connection, tableName, columnName, cancellationToken))
                        throw new InvalidOperationException(
                            $"The existing SQLite table '{tableName}' is missing expected column " +
                            $"'{columnName}'. No migration history was written; restore a backup or " +
                            "reconcile the schema before retrying.");
                }
            }

            // EnsureCreated databases have no migration history. Record only migrations whose
            // resulting tables/columns are already present, so MigrateAsync applies the missing
            // steps without touching existing member/listing/reservation data.
            var history = database.GetService<IHistoryRepository>();
            await database.Database.ExecuteSqlRawAsync(
                history.GetCreateIfNotExistsScript(), cancellationToken);

            var migrations = database.GetService<IMigrationsAssembly>().Migrations.Keys;
            var appliedMigrations = new List<string>
            {
                FindMigration(migrations, "InitialCreate")
            };

            if (IdentityTables.All(tables.Contains))
                appliedMigrations.Add(FindMigration(migrations, "AddIdentity"));

            if (tables.Contains("Messages"))
            {
                appliedMigrations.Add(FindMigration(migrations, "AddMessages"));
                if (await HasColumnAsync(connection, "Messages", "ReadAt", cancellationToken))
                    appliedMigrations.Add(FindMigration(migrations, "AddMessageReadAt"));
            }

            if (tables.Contains("Offers"))
                appliedMigrations.Add(FindMigration(migrations, "AddOffers"));

            var productVersion = database.Model.GetProductVersion()
                ?? throw new InvalidOperationException("EF Core did not provide its product version.");
            var existingHistory = await history.GetAppliedMigrationsAsync(cancellationToken);
            foreach (var migrationId in appliedMigrations.Except(
                         existingHistory.Select(row => row.MigrationId), StringComparer.Ordinal))
            {
                var script = history.GetInsertScript(new HistoryRow(
                    migrationId,
                    productVersion));
                await database.Database.ExecuteSqlRawAsync(script, cancellationToken);
            }
        }
        finally
        {
            await database.Database.CloseConnectionAsync();
        }
    }

    private static async Task<HashSet<string>> ReadTableNamesAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table'";

        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            tables.Add(reader.GetString(0));

        return tables;
    }

    private static async Task<bool> HasColumnAsync(
        DbConnection connection,
        string tableName,
        string columnName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM pragma_table_info(@tableName)
            WHERE name = @columnName
            LIMIT 1;
            """;

        var tableParameter = command.CreateParameter();
        tableParameter.ParameterName = "@tableName";
        tableParameter.Value = tableName;
        command.Parameters.Add(tableParameter);

        var columnParameter = command.CreateParameter();
        columnParameter.ParameterName = "@columnName";
        columnParameter.Value = columnName;
        command.Parameters.Add(columnParameter);

        return await command.ExecuteScalarAsync(cancellationToken) is not null;
    }

    private static string FindMigration(IEnumerable<string> migrations, string name)
        => migrations.Single(migration => migration.EndsWith($"_{name}", StringComparison.Ordinal));

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
