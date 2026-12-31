using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hydra.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ShippingSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "Auth",
                table: "Permission",
                columns: new[] { "id", "name", "normalized_name" },
                values: new object[] { 7003, "SETTING.SHIPPING_MANAGEMENT", "SETTING.SHIPPING_MANAGEMENT" });

            migrationBuilder.CreateIndex(
                name: "ix_setting_key",
                schema: "infra",
                table: "setting",
                column: "key",
                unique: true,
                filter: "key LIKE 'Settings.%'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_setting_key",
                schema: "infra",
                table: "setting");

            migrationBuilder.DeleteData(
                schema: "Auth",
                table: "Permission",
                keyColumn: "id",
                keyValue: 7003);
        }
    }
}
