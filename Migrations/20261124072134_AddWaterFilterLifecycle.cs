using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DemoCrm.Migrations
{
    /// <inheritdoc />
    public partial class AddWaterFilterLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FilterLifespanMonths",
                table: "Products",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReplacementProductId",
                table: "Products",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CustomerFilterAssets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                    ContactId = table.Column<int>(type: "INTEGER", nullable: true),
                    DeviceProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    ReplacementProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    InstalledDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastFilterChangedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    NextFilterDueDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerFilterAssets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerFilterAssets_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CustomerFilterAssets_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CustomerFilterAssets_Products_DeviceProductId",
                        column: x => x.DeviceProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerFilterAssets_Products_ReplacementProductId",
                        column: x => x.ReplacementProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_ReplacementProductId",
                table: "Products",
                column: "ReplacementProductId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFilterAssets_CompanyId",
                table: "CustomerFilterAssets",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFilterAssets_ContactId",
                table: "CustomerFilterAssets",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFilterAssets_DeviceProductId",
                table: "CustomerFilterAssets",
                column: "DeviceProductId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFilterAssets_NextFilterDueDate",
                table: "CustomerFilterAssets",
                column: "NextFilterDueDate");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFilterAssets_ReplacementProductId",
                table: "CustomerFilterAssets",
                column: "ReplacementProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Products_ReplacementProductId",
                table: "Products",
                column: "ReplacementProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_Products_ReplacementProductId",
                table: "Products");

            migrationBuilder.DropTable(
                name: "CustomerFilterAssets");

            migrationBuilder.DropIndex(
                name: "IX_Products_ReplacementProductId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "FilterLifespanMonths",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ReplacementProductId",
                table: "Products");
        }
    }
}
