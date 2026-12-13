using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMarket.Api.Infrastructure.Ef.Migrations;

/// <inheritdoc />
public partial class _20261213110749_AddMessages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Messages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ListingId = table.Column<Guid>(type: "TEXT", nullable: false),
                SenderId = table.Column<Guid>(type: "TEXT", nullable: false),
                RecipientId = table.Column<Guid>(type: "TEXT", nullable: false),
                Body = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                SentAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Messages", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ListingId",
            table: "Messages",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_RecipientId",
            table: "Messages",
            column: "RecipientId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_SenderId",
            table: "Messages",
            column: "SenderId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Messages");
    }
}
