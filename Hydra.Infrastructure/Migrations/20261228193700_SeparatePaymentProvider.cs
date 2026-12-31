using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hydra.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeparatePaymentProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "payment_type_id",
                schema: "Sale",
                table: "Payment",
                newName: "payment_method_id");

            migrationBuilder.AddColumn<byte>(
                name: "payment_provider_id",
                schema: "Sale",
                table: "Payment",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "payment_provider_id",
                schema: "Sale",
                table: "Order",
                type: "smallint",
                nullable: true);

            // Convert the original wire values atomically. Offline methods and unknown rows stay untouched.
            foreach (var table in new[] { "Order", "Payment" })
                migrationBuilder.Sql($"""
                    UPDATE "Sale"."{table}"
                    SET payment_provider_id = CASE payment_method_id WHEN 0 THEN 1 WHEN 1 THEN 2 END,
                        payment_method_id = 0
                    WHERE payment_method_id IN (0, 1);
                    """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restore PayPal's original value before removing the processor columns.
            foreach (var table in new[] { "Order", "Payment" })
                migrationBuilder.Sql($"""
                    UPDATE "Sale"."{table}" SET payment_method_id = 1
                    WHERE payment_method_id = 0 AND payment_provider_id = 2;
                    """);

            migrationBuilder.DropColumn(
                name: "payment_provider_id",
                schema: "Sale",
                table: "Payment");

            migrationBuilder.DropColumn(
                name: "payment_provider_id",
                schema: "Sale",
                table: "Order");

            migrationBuilder.RenameColumn(
                name: "payment_method_id",
                schema: "Sale",
                table: "Payment",
                newName: "payment_type_id");
        }
    }
}
