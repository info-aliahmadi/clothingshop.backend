using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hydra.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WalletCurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_store_credit_account_user_id",
                schema: "Sale",
                table: "StoreCreditAccount");

            migrationBuilder.AddColumn<int>(
                name: "currency_type",
                schema: "Sale",
                table: "StoreCreditAccount",
                type: "integer",
                nullable: false,
                defaultValue: 2); // Existing accounts hold tomans.

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_account_user_id_currency_type",
                schema: "Sale",
                table: "StoreCreditAccount",
                columns: new[] { "user_id", "currency_type" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse to discard the currency of a foreign wallet on rollback.
            migrationBuilder.Sql("""
                DO $wallet$ BEGIN
                    IF EXISTS (SELECT 1 FROM "Sale"."StoreCreditAccount" WHERE currency_type <> 2) THEN
                        RAISE EXCEPTION 'Reconcile foreign wallets before downgrading.';
                    END IF;
                END $wallet$;
                """);
            migrationBuilder.DropIndex(
                name: "ix_store_credit_account_user_id_currency_type",
                schema: "Sale",
                table: "StoreCreditAccount");

            migrationBuilder.DropColumn(
                name: "currency_type",
                schema: "Sale",
                table: "StoreCreditAccount");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_account_user_id",
                schema: "Sale",
                table: "StoreCreditAccount",
                column: "user_id",
                unique: true);
        }
    }
}
