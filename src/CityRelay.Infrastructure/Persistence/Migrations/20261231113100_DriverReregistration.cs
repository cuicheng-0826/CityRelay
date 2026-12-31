using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityRelay.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DriverReregistration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropUniqueConstraint(
                name: "UQ_Drivers_UserId",
                table: "Drivers");

            migrationBuilder.CreateIndex(
                name: "UX_Drivers_UserId_Active",
                table: "Drivers",
                column: "UserId",
                unique: true,
                filter: "[DriverStatus] <> 3");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Drivers_UserId_Active",
                table: "Drivers");

            migrationBuilder.AddUniqueConstraint(
                name: "UQ_Drivers_UserId",
                table: "Drivers",
                column: "UserId");
        }
    }
}
