using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Hydra.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DynamicProductAttributeTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductAttributeType",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:IdentitySequenceOptions", "'1000', '1', '', '', 'False', '1'")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    filterable = table.Column<bool>(type: "boolean", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_attribute_type", x => x.id);
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "ProductAttributeType",
                columns: new[] { "id", "display_name", "display_order", "filterable", "key" },
                values: new object[,]
                {
                    { 0, "Color", 0, false, "color" },
                    { 1, "Size", 1, false, "size" },
                    { 2, "Weight", 2, false, "weight" },
                    { 3, "Length", 3, false, "length" },
                    { 4, "Width", 4, false, "width" },
                    { 5, "Height", 5, false, "height" },
                    { 6, "Material", 6, false, "material" },
                    { 7, "Style", 7, false, "style" },
                    { 8, "Pattern", 8, false, "pattern" },
                    { 9, "Brand", 9, false, "brand" },
                    { 10, "Model", 10, false, "model" },
                    { 11, "AgeRange", 11, false, "agerange" },
                    { 12, "Occasion", 12, false, "occasion" },
                    { 13, "Gender", 13, false, "gender" },
                    { 17, "FitAndCare", 17, false, "fitandcare" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_product_attribute_type_key",
                schema: "Sale",
                table: "ProductAttributeType",
                column: "key",
                unique: true);

            // Preserve any older catalog IDs without assigning them a new meaning.
            migrationBuilder.Sql("""
                INSERT INTO "Sale"."ProductAttributeType" (id, display_name, display_order, filterable, key)
                SELECT DISTINCT attribute_type, 'Legacy ' || attribute_type, 0, false, 'legacy-' || attribute_type
                FROM "Sale"."ProductAttribute"
                ON CONFLICT (id) DO NOTHING;
                SELECT setval(pg_get_serial_sequence('"Sale"."ProductAttributeType"', 'id'),
                    GREATEST(1000, MAX(id)::bigint + 1), false) FROM "Sale"."ProductAttributeType";
                """);

            migrationBuilder.AddForeignKey(
                name: "fk_product_attribute_product_attribute_type_attribute_type",
                schema: "Sale",
                table: "ProductAttribute",
                column: "attribute_type",
                principalSchema: "Sale",
                principalTable: "ProductAttributeType",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_product_attribute_product_attribute_type_attribute_type",
                schema: "Sale",
                table: "ProductAttribute");

            migrationBuilder.DropTable(
                name: "ProductAttributeType",
                schema: "Sale");
        }
    }
}
