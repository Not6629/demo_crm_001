using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DemoCrm.Migrations
{
    /// <inheritdoc />
    public partial class AddDealCostAndUserQuotas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MonthlySalesQuota",
                table: "Users",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 50000m);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedCost",
                table: "Deals",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MonthlySalesQuota",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "EstimatedCost",
                table: "Deals");
        }
    }
}
