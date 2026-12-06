using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// Creates new SQLite schemas with <c>EnsureCreated</c> and adds the chat table to existing
/// databases. It lives here as a hosted service and holds no EF state between scopes.
/// </summary>
internal sealed class EfDatabaseInitializer : IHostedService
{
    private const string CreateMessagesTableSql = """
        CREATE TABLE IF NOT EXISTS "Messages" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Messages" PRIMARY KEY,
            "ListingId" TEXT NOT NULL,
            "SenderId" TEXT NOT NULL,
            "RecipientId" TEXT NOT NULL,
            "Body" TEXT NOT NULL,
            "SentAt" TEXT NOT NULL,
            "ReadAt" TEXT NULL
        );
        """;

    private readonly IServiceScopeFactory _scopeFactory;

    public EfDatabaseInitializer(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(CreateMessagesTableSql, cancellationToken);
        await EnsureReadAtColumnAsync(db, cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """CREATE INDEX IF NOT EXISTS "IX_Messages_ListingId" ON "Messages" ("ListingId");""",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """CREATE INDEX IF NOT EXISTS "IX_Messages_SenderId" ON "Messages" ("SenderId");""",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """CREATE INDEX IF NOT EXISTS "IX_Messages_RecipientId" ON "Messages" ("RecipientId");""",
            cancellationToken);
    }

    private static async Task EnsureReadAtColumnAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = db.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = """PRAGMA table_info("Messages");""";

            var hasReadAtColumn = false;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    if (reader.GetString(1) == "ReadAt")
                    {
                        hasReadAtColumn = true;
                        break;
                    }
                }
            }

            if (!hasReadAtColumn)
            {
                await db.Database.ExecuteSqlRawAsync(
                    """ALTER TABLE "Messages" ADD COLUMN "ReadAt" TEXT NULL;""",
                    cancellationToken);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
