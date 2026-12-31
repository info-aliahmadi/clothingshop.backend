using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hydra.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VariantSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "display_type",
                schema: "Sale",
                table: "ProductAttributeType",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<bool>(
                name: "is_enabled",
                schema: "Sale",
                table: "ProductAttributeType",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_variant",
                schema: "Sale",
                table: "ProductAttributeType",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 1,
                columns: new[] { "display_type", "filterable", "is_enabled", "is_variant" },
                values: new object[] { 2, true, true, true });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 2,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 4,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 5,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 6,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 7,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 8,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 9,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 10,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 11,
                columns: new[] { "display_type", "filterable", "is_enabled", "is_variant" },
                values: new object[] { 2, true, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 12,
                columns: new[] { "display_type", "filterable", "is_enabled", "is_variant" },
                values: new object[] { 2, true, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 13,
                columns: new[] { "display_type", "filterable", "is_enabled", "is_variant" },
                values: new object[] { 2, true, true, false });

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 17,
                columns: new[] { "display_type", "is_enabled", "is_variant" },
                values: new object[] { 2, true, false });
            migrationBuilder.Sql("""
                UPDATE "Sale"."ProductAttributeType"
                SET display_type = 3, filterable = true, is_variant = true WHERE id = 0;
                UPDATE "Sale"."ProductAttributeType" SET is_variant = true
                WHERE id IN (SELECT a.attribute_type FROM "Sale"."ProductAttribute" a
                    JOIN "Sale"."ProductVariantAttribute" v ON v.attribute_id = a.id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "display_type",
                schema: "Sale",
                table: "ProductAttributeType");

            migrationBuilder.DropColumn(
                name: "is_enabled",
                schema: "Sale",
                table: "ProductAttributeType");

            migrationBuilder.DropColumn(
                name: "is_variant",
                schema: "Sale",
                table: "ProductAttributeType");

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 1,
                column: "filterable",
                value: false);

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 11,
                column: "filterable",
                value: false);

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 12,
                column: "filterable",
                value: false);

            migrationBuilder.UpdateData(
                schema: "Sale",
                table: "ProductAttributeType",
                keyColumn: "id",
                keyValue: 13,
                column: "filterable",
                value: false);
        }
    }
}
