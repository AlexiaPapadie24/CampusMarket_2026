using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMarket.Api.Infrastructure.Ef.Migrations;

/// <inheritdoc />
public partial class _20261213110653_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {


        migrationBuilder.CreateTable(
            name: "Listings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                SellerId = table.Column<Guid>(type: "TEXT", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: false),
                Category = table.Column<string>(type: "TEXT", nullable: false),
                Condition = table.Column<string>(type: "TEXT", nullable: false),
                AskingPrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                OriginalPrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                AgeInMonths = table.Column<int>(type: "INTEGER", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                SoldPrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                Version = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Listings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Members",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Email = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Members", x => x.Id);
            });


        migrationBuilder.CreateTable(
            name: "Reservations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ListingId = table.Column<Guid>(type: "TEXT", nullable: false),
                BuyerId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reservations", x => x.Id);
            });














        migrationBuilder.CreateIndex(
            name: "IX_Reservations_BuyerId",
            table: "Reservations",
            column: "BuyerId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_ListingId",
            table: "Reservations",
            column: "ListingId");

        migrationBuilder.CreateIndex(
            name: "IX_Members_Email",
            table: "Members",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {





        migrationBuilder.DropTable(
            name: "Listings");

        migrationBuilder.DropTable(
            name: "Members");


        migrationBuilder.DropTable(
            name: "Reservations");


    }
}
