using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMarket.Api.Infrastructure.Ef.Migrations;

/// <inheritdoc />
public partial class _20261214010000_AddOffers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Offers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ListingId = table.Column<Guid>(type: "TEXT", nullable: false),
                BuyerId = table.Column<Guid>(type: "TEXT", nullable: false),
                SellerId = table.Column<Guid>(type: "TEXT", nullable: false),
                Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                CounterAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Offers", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Offers_BuyerId",
            table: "Offers",
            column: "BuyerId");

        migrationBuilder.CreateIndex(
            name: "IX_Offers_ListingId",
            table: "Offers",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_Offers_SellerId",
            table: "Offers",
            column: "SellerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Offers");
    }
}
