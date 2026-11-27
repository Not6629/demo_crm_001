using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DemoCrm.Migrations
{
    /// <inheritdoc />
    public partial class AddDealUpdatedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "Deals",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_Deals_Stage_UpdatedAtUtc",
                table: "Deals",
                columns: new[] { "Stage", "UpdatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Deals_Stage_UpdatedAtUtc",
                table: "Deals");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "Deals");
        }
    }
}
