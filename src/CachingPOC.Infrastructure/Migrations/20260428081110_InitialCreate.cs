using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CachingPOC.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Countries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    IsoCode2 = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    IsoCode3 = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    PhoneCode = table.Column<string>(type: "TEXT", maxLength: 6, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Currencies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Symbol = table.Column<string>(type: "TEXT", maxLength: 5, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Currencies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Sku = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Price = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Code", "CreatedAt", "Description", "IsActive", "Name", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, "ELEC", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(2258), "Electronic devices and accessories", true, "Electronics", null },
                    { 2, "CLTH", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(2725), "Apparel and fashion items", true, "Clothing", null },
                    { 3, "BOOK", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(2726), "Physical and digital books", true, "Books", null },
                    { 4, "HOME", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(2727), "Home improvement and garden products", true, "Home & Garden", null },
                    { 5, "SPRT", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(2728), "Sports and outdoor equipment", true, "Sports", null }
                });

            migrationBuilder.InsertData(
                table: "Countries",
                columns: new[] { "Id", "CreatedAt", "IsActive", "IsoCode2", "IsoCode3", "Name", "PhoneCode", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(7157), true, "US", "USA", "United States", "+1", null },
                    { 2, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(7535), true, "GB", "GBR", "United Kingdom", "+44", null },
                    { 3, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(7537), true, "DE", "DEU", "Germany", "+49", null },
                    { 4, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(7538), true, "FR", "FRA", "France", "+33", null },
                    { 5, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(7539), true, "JP", "JPN", "Japan", "+81", null },
                    { 6, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(7540), true, "AU", "AUS", "Australia", "+61", null },
                    { 7, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(7541), true, "CA", "CAN", "Canada", "+1", null }
                });

            migrationBuilder.InsertData(
                table: "Currencies",
                columns: new[] { "Id", "Code", "CreatedAt", "IsActive", "Name", "Symbol", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, "USD", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(7794), true, "US Dollar", "$", null },
                    { 2, "GBP", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(8156), true, "British Pound", "£", null },
                    { 3, "EUR", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(8158), true, "Euro", "€", null },
                    { 4, "JPY", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(8160), true, "Japanese Yen", "¥", null },
                    { 5, "AUD", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(8161), true, "Australian Dollar", "A$", null },
                    { 6, "CAD", new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(8161), true, "Canadian Dollar", "C$", null }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CategoryId", "CreatedAt", "IsActive", "Name", "Price", "Sku", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, 1, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(8574), true, "Laptop Pro 15", 1299.99m, "ELEC-001", null },
                    { 2, 1, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(9082), true, "Wireless Headset", 149.99m, "ELEC-002", null },
                    { 3, 2, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(9085), true, "Slim Fit Jeans", 59.99m, "CLTH-001", null },
                    { 4, 5, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(9086), true, "Running Shoes", 89.99m, "SPRT-001", null },
                    { 5, 3, new DateTime(2026, 4, 28, 8, 11, 10, 305, DateTimeKind.Utc).AddTicks(9087), true, "Clean Code (Book)", 39.99m, "BOOK-001", null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Code",
                table: "Categories",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Countries_IsoCode2",
                table: "Countries",
                column: "IsoCode2",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Currencies_Code",
                table: "Currencies",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_Sku",
                table: "Products",
                column: "Sku",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Countries");

            migrationBuilder.DropTable(
                name: "Currencies");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
