using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Hydra.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class init_1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Sale");

            migrationBuilder.EnsureSchema(
                name: "Cms");

            migrationBuilder.EnsureSchema(
                name: "Crm");

            migrationBuilder.EnsureSchema(
                name: "FS");

            migrationBuilder.EnsureSchema(
                name: "Socials");

            migrationBuilder.EnsureSchema(
                name: "infra");

            migrationBuilder.EnsureSchema(
                name: "Auth");

            migrationBuilder.CreateTable(
                name: "Bundle",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    show_on_homepage = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bundle", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Country",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    two_letter_iso_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    three_letter_iso_code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    allows_billing = table.Column<bool>(type: "boolean", nullable: false),
                    allows_shipping = table.Column<bool>(type: "boolean", nullable: false),
                    numeric_iso_code = table.Column<int>(type: "integer", nullable: false),
                    subject_to_vat = table.Column<bool>(type: "boolean", nullable: false),
                    published = table.Column<bool>(type: "boolean", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    limited_to_stores = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_country", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Discount",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    coupon_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    admin_comment = table.Column<string>(type: "text", nullable: true),
                    discount_type_id = table.Column<int>(type: "integer", nullable: false),
                    use_percentage = table.Column<bool>(type: "boolean", nullable: false),
                    discount_percentage = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                    discount_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                    maximum_discount_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                    start_date_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    end_date_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    requires_coupon_code = table.Column<bool>(type: "boolean", nullable: false),
                    discount_limitation_id = table.Column<int>(type: "integer", nullable: false),
                    limitation_times = table.Column<int>(type: "integer", nullable: true),
                    maximum_discounted_quantity = table.Column<int>(type: "integer", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    order_total = table.Column<decimal>(type: "numeric", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_discount", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "EmailInbox",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    uid = table.Column<string>(type: "text", nullable: false),
                    subject = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    date = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    register_date = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    is_pin = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_inbox", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "InstagramConnection",
                schema: "Socials",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    instagram_user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    username = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    profile_picture_url = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    facebook_page_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    facebook_page_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    encrypted_access_token = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    encrypted_page_access_token = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    token_expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    granted_scopes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    connected_by_user_id = table.Column<int>(type: "integer", nullable: false),
                    connected_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instagram_connection", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "language",
                schema: "infra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false),
                    culture_info = table.Column<string>(type: "text", nullable: false),
                    is_visible = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_language", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "LinkSection",
                schema: "Cms",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    key = table.Column<string>(type: "text", nullable: false),
                    title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    is_visible = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_link_section", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Menu",
                schema: "Cms",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    url = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    preview_image_id = table.Column<int>(type: "integer", nullable: true),
                    color = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    order = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: true),
                    parent_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_menu", x => x.id);
                    table.ForeignKey(
                        name: "fk_menu_menu_parent_id",
                        column: x => x.parent_id,
                        principalSchema: "Cms",
                        principalTable: "Menu",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "NotificationActivity",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    audience = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    event_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: true),
                    actor_user_id = table.Column<int>(type: "integer", nullable: true),
                    related_entity_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    related_entity_id = table.Column<int>(type: "integer", nullable: true),
                    email_sent = table.Column<bool>(type: "boolean", nullable: false),
                    sms_sent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notification_activity", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Permission",
                schema: "Auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    normalized_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permission", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ProductTag",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false),
                    key = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_tag", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Role",
                schema: "Auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: true),
                    normalized_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "SearchTerm",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    keyword = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    count = table.Column<int>(type: "integer", nullable: false),
                    last_searched_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_result_count = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_search_term", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "setting",
                schema: "infra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    key = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    value = table.Column<string>(type: "text", nullable: true),
                    value_type = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_setting", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "SubscribeLabel",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    insert_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subscribe_label", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Tag",
                schema: "Cms",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tag", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "TaxCategory",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tax_category", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Topic",
                schema: "Cms",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    parent_id = table.Column<int>(type: "integer", nullable: true),
                    register_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_topic", x => x.id);
                    table.ForeignKey(
                        name: "fk_topic_topic_parent_id",
                        column: x => x.parent_id,
                        principalSchema: "Cms",
                        principalTable: "Topic",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "User",
                schema: "Auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    register_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    default_language = table.Column<byte>(type: "smallint", nullable: true),
                    default_theme = table.Column<byte>(type: "smallint", nullable: true),
                    avatar = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    security_stamp = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    phone_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "StateProvince",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    abbreviation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    country_id = table.Column<int>(type: "integer", nullable: false),
                    published = table.Column<bool>(type: "boolean", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_state_province", x => x.id);
                    table.ForeignKey(
                        name: "FK_StateProvince_Country",
                        column: x => x.country_id,
                        principalSchema: "Sale",
                        principalTable: "Country",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmailInboxAttachment",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    email_inbox_id = table.Column<int>(type: "integer", nullable: false),
                    attachment_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_inbox_attachment", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_inbox_attachment_email_inbox_email_inbox_id",
                        column: x => x.email_inbox_id,
                        principalSchema: "Crm",
                        principalTable: "EmailInbox",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmailInboxFromAddress",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    email_inbox_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    address = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_inbox_from_address", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_inbox_from_address_email_inbox_email_inbox_id",
                        column: x => x.email_inbox_id,
                        principalSchema: "Crm",
                        principalTable: "EmailInbox",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmailInboxToAddress",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    email_inbox_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    address = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_inbox_to_address", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_inbox_to_address_email_inbox_email_inbox_id",
                        column: x => x.email_inbox_id,
                        principalSchema: "Crm",
                        principalTable: "EmailInbox",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmailOutbox",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    replay_to_id = table.Column<int>(type: "integer", nullable: true),
                    subject = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    register_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_draft = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_outbox", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_outbox_email_inbox_replay_to_id",
                        column: x => x.replay_to_id,
                        principalSchema: "Crm",
                        principalTable: "EmailInbox",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "InstagramCommentRule",
                schema: "Socials",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    connection_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    keyword = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    match_mode = table.Column<int>(type: "integer", nullable: false),
                    action = table.Column<int>(type: "integer", nullable: false),
                    reply_template = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instagram_comment_rule", x => x.id);
                    table.ForeignKey(
                        name: "fk_instagram_comment_rule_instagram_connection_connection_id",
                        column: x => x.connection_id,
                        principalSchema: "Socials",
                        principalTable: "InstagramConnection",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstagramConversation",
                schema: "Socials",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    connection_id = table.Column<int>(type: "integer", nullable: false),
                    participant_ig_sid = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    participant_username = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    participant_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    participant_profile_picture_url = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    last_message_preview = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    last_message_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_message_from_customer = table.Column<bool>(type: "boolean", nullable: false),
                    unread_count = table.Column<int>(type: "integer", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instagram_conversation", x => x.id);
                    table.ForeignKey(
                        name: "fk_instagram_conversation_instagram_connection_connection_id",
                        column: x => x.connection_id,
                        principalSchema: "Socials",
                        principalTable: "InstagramConnection",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstagramMediaJob",
                schema: "Socials",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    connection_id = table.Column<int>(type: "integer", nullable: false),
                    media_type = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    caption = table.Column<string>(type: "character varying(2200)", maxLength: 2200, nullable: true),
                    file_ids_json = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    cover_file_id = table.Column<int>(type: "integer", nullable: true),
                    share_to_feed = table.Column<bool>(type: "boolean", nullable: false),
                    scheduled_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    published_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: false),
                    container_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    published_media_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    permalink = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    error_message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    hangfire_job_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instagram_media_job", x => x.id);
                    table.ForeignKey(
                        name: "fk_instagram_media_job_instagram_connection_connection_id",
                        column: x => x.connection_id,
                        principalSchema: "Socials",
                        principalTable: "InstagramConnection",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "permission_role",
                schema: "Auth",
                columns: table => new
                {
                    permissions_id = table.Column<int>(type: "integer", nullable: false),
                    roles_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permission_role", x => new { x.permissions_id, x.roles_id });
                    table.ForeignKey(
                        name: "fk_permission_role_permissions_permissions_id",
                        column: x => x.permissions_id,
                        principalSchema: "Auth",
                        principalTable: "Permission",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_permission_role_role_roles_id",
                        column: x => x.roles_id,
                        principalSchema: "Auth",
                        principalTable: "Role",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoleClaim",
                schema: "Auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_id = table.Column<int>(type: "integer", nullable: false),
                    claim_type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_claim", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_claim_asp_net_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "Auth",
                        principalTable: "Role",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Subscribe",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    subscribe_label_id = table.Column<int>(type: "integer", nullable: false),
                    email = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    insert_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subscribe", x => x.id);
                    table.ForeignKey(
                        name: "FK_Subscribe_SubscribeLabel",
                        column: x => x.subscribe_label_id,
                        principalSchema: "Crm",
                        principalTable: "SubscribeLabel",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TaxRate",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    country_id = table.Column<int>(type: "integer", nullable: false),
                    tax_category_id = table.Column<int>(type: "integer", nullable: false),
                    percentage = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tax_rate", x => x.id);
                    table.ForeignKey(
                        name: "FK_TaxRate_Country",
                        column: x => x.country_id,
                        principalSchema: "Sale",
                        principalTable: "Country",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TaxRate_TaxCategory",
                        column: x => x.tax_category_id,
                        principalSchema: "Sale",
                        principalTable: "TaxCategory",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AbandonedCartReminder",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    last_cart_updated_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    reminder_count = table.Column<int>(type: "integer", nullable: false),
                    last_sent_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_abandoned_cart_reminder", x => x.id);
                    table.ForeignKey(
                        name: "FK_AbandonedCartReminder_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CreditWithdrawalRequest",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    account_holder_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    bank_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    iban_or_card = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    customer_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    admin_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    payout_reference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    processed_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    processed_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_withdrawal_request", x => x.id);
                    table.ForeignKey(
                        name: "FK_CreditWithdrawalRequest_ProcessedBy",
                        column: x => x.processed_by_user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CreditWithdrawalRequest_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FileUpload",
                schema: "FS",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    file_name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    directory = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    thumbnail = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    extension = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    size = table.Column<long>(type: "bigint", nullable: false),
                    tags = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    alt = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    upload_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_file_upload", x => x.id);
                    table.ForeignKey(
                        name: "fk_file_upload_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Message",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    message_type = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    from_user_id = table.Column<int>(type: "integer", nullable: true),
                    subject = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    content = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    register_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    is_draft = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_message", x => x.id);
                    table.ForeignKey(
                        name: "fk_message_user_from_user_id",
                        column: x => x.from_user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "Page",
                schema: "Cms",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    page_title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    subject = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    register_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    writer_id = table.Column<int>(type: "integer", nullable: false),
                    editor_id = table.Column<int>(type: "integer", nullable: true),
                    edit_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_page", x => x.id);
                    table.ForeignKey(
                        name: "fk_page_user_editor_id",
                        column: x => x.editor_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_page_user_writer_id",
                        column: x => x.writer_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PushSubscription",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    endpoint = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    p256dh = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    auth = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    client = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_used_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_push_subscription", x => x.id);
                    table.ForeignKey(
                        name: "fk_push_subscription_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StoreCreditAccount",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    available_balance = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    reserved_balance = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_store_credit_account", x => x.id);
                    table.ForeignKey(
                        name: "FK_StoreCreditAccount_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserClaim",
                schema: "Auth",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    claim_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    claim_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_claim", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_claim_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserLogin",
                schema: "Auth",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    provider_key = table.Column<string>(type: "text", nullable: false),
                    provider_display_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    user_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_login", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_user_login_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserRole",
                schema: "Auth",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    role_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_role", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_user_role_role_role_id",
                        column: x => x.role_id,
                        principalSchema: "Auth",
                        principalTable: "Role",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_role_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserToken",
                schema: "Auth",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_token", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_user_token_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Address",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    country_id = table.Column<int>(type: "integer", nullable: false),
                    state_province_id = table.Column<int>(type: "integer", nullable: false),
                    city = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false),
                    county = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: true),
                    zip_postal_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    address1 = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    phone_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    geo_location = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    is_default = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_address", x => x.id);
                    table.ForeignKey(
                        name: "fk_address_country_country_id",
                        column: x => x.country_id,
                        principalSchema: "Sale",
                        principalTable: "Country",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_address_state_province_state_province_id",
                        column: x => x.state_province_id,
                        principalSchema: "Sale",
                        principalTable: "StateProvince",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_address_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmailOutboxAttachment",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    email_outbox_id = table.Column<int>(type: "integer", nullable: false),
                    attachment_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_outbox_attachment", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_outbox_attachment_email_outbox_email_outbox_id",
                        column: x => x.email_outbox_id,
                        principalSchema: "Crm",
                        principalTable: "EmailOutbox",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmailOutboxFromAddress",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    email_outbox_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    address = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_outbox_from_address", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_outbox_from_address_email_outbox_email_outbox_id",
                        column: x => x.email_outbox_id,
                        principalSchema: "Crm",
                        principalTable: "EmailOutbox",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmailOutboxToAddress",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    email_outbox_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    address = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_outbox_to_address", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_outbox_to_address_email_outbox_email_outbox_id",
                        column: x => x.email_outbox_id,
                        principalSchema: "Crm",
                        principalTable: "EmailOutbox",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstagramComment",
                schema: "Socials",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    connection_id = table.Column<int>(type: "integer", nullable: false),
                    external_comment_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    media_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    parent_comment_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    text = table.Column<string>(type: "character varying(2200)", maxLength: 2200, nullable: true),
                    from_ig_sid = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    from_username = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    commented_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_hidden = table.Column<bool>(type: "boolean", nullable: false),
                    is_from_owner = table.Column<bool>(type: "boolean", nullable: false),
                    has_public_reply = table.Column<bool>(type: "boolean", nullable: false),
                    private_reply_sent = table.Column<bool>(type: "boolean", nullable: false),
                    matched_rule_id = table.Column<int>(type: "integer", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instagram_comment", x => x.id);
                    table.ForeignKey(
                        name: "fk_instagram_comment_instagram_comment_rule_matched_rule_id",
                        column: x => x.matched_rule_id,
                        principalSchema: "Socials",
                        principalTable: "InstagramCommentRule",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_instagram_comment_instagram_connection_connection_id",
                        column: x => x.connection_id,
                        principalSchema: "Socials",
                        principalTable: "InstagramConnection",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstagramMessage",
                schema: "Socials",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    conversation_id = table.Column<int>(type: "integer", nullable: false),
                    external_message_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    direction = table.Column<int>(type: "integer", nullable: false),
                    text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    attachment_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    attachment_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    sent_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    is_human_agent = table.Column<bool>(type: "boolean", nullable: false),
                    sent_by_admin_user_id = table.Column<int>(type: "integer", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_instagram_message", x => x.id);
                    table.ForeignKey(
                        name: "fk_instagram_message_instagram_conversation_conversation_id",
                        column: x => x.conversation_id,
                        principalSchema: "Socials",
                        principalTable: "InstagramConversation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Article",
                schema: "Cms",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    subject = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    preview_image_id = table.Column<int>(type: "integer", nullable: true),
                    preview_image_url = table.Column<string>(type: "text", nullable: true),
                    register_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    publish_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    writer_id = table.Column<int>(type: "integer", nullable: false),
                    editor_id = table.Column<int>(type: "integer", nullable: true),
                    edit_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_pinned = table.Column<bool>(type: "boolean", nullable: false),
                    is_draft = table.Column<bool>(type: "boolean", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    meta_title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    meta_description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    meta_keywords = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    view_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_article", x => x.id);
                    table.ForeignKey(
                        name: "fk_article_file_upload_preview_image_id",
                        column: x => x.preview_image_id,
                        principalSchema: "FS",
                        principalTable: "FileUpload",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_article_user_editor_id",
                        column: x => x.editor_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_article_user_writer_id",
                        column: x => x.writer_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Category",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false),
                    key = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false),
                    meta_keywords = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    meta_title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    meta_description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    parent_category_id = table.Column<int>(type: "integer", nullable: true),
                    image_preview_id = table.Column<int>(type: "integer", nullable: true),
                    color = table.Column<string>(type: "text", nullable: true),
                    show_on_homepage = table.Column<bool>(type: "boolean", nullable: false),
                    published = table.Column<bool>(type: "boolean", nullable: false),
                    deleted = table.Column<bool>(type: "boolean", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_category", x => x.id);
                    table.ForeignKey(
                        name: "fk_category_category_parent_category_id",
                        column: x => x.parent_category_id,
                        principalSchema: "Sale",
                        principalTable: "Category",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_category_file_upload_image_preview_id",
                        column: x => x.image_preview_id,
                        principalSchema: "FS",
                        principalTable: "FileUpload",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Link",
                schema: "Cms",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    url = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    image_preview_id = table.Column<int>(type: "integer", nullable: true),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    link_section_id = table.Column<int>(type: "integer", nullable: false),
                    order = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_link", x => x.id);
                    table.ForeignKey(
                        name: "fk_link_file_upload_image_preview_id",
                        column: x => x.image_preview_id,
                        principalSchema: "FS",
                        principalTable: "FileUpload",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_link_link_section_link_section_id",
                        column: x => x.link_section_id,
                        principalSchema: "Cms",
                        principalTable: "LinkSection",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_link_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "Manufacturer",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false),
                    meta_keywords = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    meta_title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    meta_description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    image_preview_id = table.Column<int>(type: "integer", nullable: true),
                    published = table.Column<bool>(type: "boolean", nullable: false),
                    deleted = table.Column<bool>(type: "boolean", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_manufacturer", x => x.id);
                    table.ForeignKey(
                        name: "fk_manufacturer_file_upload_image_preview_id",
                        column: x => x.image_preview_id,
                        principalSchema: "FS",
                        principalTable: "FileUpload",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Product",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    sku = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    meta_keywords = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    meta_title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    short_description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    full_description = table.Column<string>(type: "text", nullable: false),
                    admin_comment = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    meta_description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    tax_category_id = table.Column<int>(type: "integer", nullable: false),
                    min_stock_quantity = table.Column<int>(type: "integer", nullable: false),
                    notify_admin_for_quantity_below = table.Column<bool>(type: "boolean", nullable: false),
                    order_minimum_quantity = table.Column<int>(type: "integer", nullable: false),
                    order_maximum_quantity = table.Column<int>(type: "integer", nullable: false),
                    available_start_date_time_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    available_end_date_time_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    approved_rating_sum = table.Column<int>(type: "integer", nullable: false),
                    approved_total_reviews = table.Column<int>(type: "integer", nullable: false),
                    has_discounts_applied = table.Column<bool>(type: "boolean", nullable: false),
                    mark_as_new = table.Column<bool>(type: "boolean", nullable: false),
                    mark_as_new_start_date_time_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    mark_as_new_end_date_time_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    not_returnable = table.Column<bool>(type: "boolean", nullable: false),
                    allowed_quantities = table.Column<bool>(type: "boolean", nullable: false),
                    is_tax_exempt = table.Column<bool>(type: "boolean", nullable: false),
                    show_on_homepage = table.Column<bool>(type: "boolean", nullable: false),
                    is_free_shipping = table.Column<bool>(type: "boolean", nullable: false),
                    allow_customer_reviews = table.Column<bool>(type: "boolean", nullable: false),
                    display_stock_quantity = table.Column<bool>(type: "boolean", nullable: false),
                    disable_buy_button = table.Column<bool>(type: "boolean", nullable: false),
                    disable_wishlist_button = table.Column<bool>(type: "boolean", nullable: false),
                    available_for_pre_order = table.Column<bool>(type: "boolean", nullable: false),
                    call_for_price = table.Column<bool>(type: "boolean", nullable: false),
                    published = table.Column<bool>(type: "boolean", nullable: false),
                    deleted = table.Column<bool>(type: "boolean", nullable: false),
                    create_user_id = table.Column<int>(type: "integer", nullable: true),
                    image_preview_id = table.Column<int>(type: "integer", nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    update_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    delivery_date_type = table.Column<int>(type: "integer", nullable: false),
                    currency_type = table.Column<int>(type: "integer", nullable: false),
                    measure_type = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product", x => x.id);
                    table.ForeignKey(
                        name: "FK_Product_ImagePreview",
                        column: x => x.image_preview_id,
                        principalSchema: "FS",
                        principalTable: "FileUpload",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Product_TaxCategory",
                        column: x => x.tax_category_id,
                        principalSchema: "Sale",
                        principalTable: "TaxCategory",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_user_create_user_id",
                        column: x => x.create_user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_product_user_update_user_id",
                        column: x => x.update_user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "ProductAttribute",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    attribute_type = table.Column<int>(type: "integer", nullable: false),
                    image_preview_id = table.Column<int>(type: "integer", nullable: true),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_attribute", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_attribute_file_upload_image_preview_id",
                        column: x => x.image_preview_id,
                        principalSchema: "FS",
                        principalTable: "FileUpload",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Slideshow",
                schema: "Cms",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    header = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    preview_image_id = table.Column<int>(type: "integer", nullable: true),
                    preview_image_url = table.Column<string>(type: "text", nullable: true),
                    order = table.Column<int>(type: "integer", nullable: false),
                    is_visible = table.Column<bool>(type: "boolean", nullable: false),
                    create_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_slideshow", x => x.id);
                    table.ForeignKey(
                        name: "fk_slideshow_file_upload_preview_image_id",
                        column: x => x.preview_image_id,
                        principalSchema: "FS",
                        principalTable: "FileUpload",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_slideshow_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MessageAttachment",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    message_id = table.Column<int>(type: "integer", nullable: false),
                    attachment_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_message_attachment", x => x.id);
                    table.ForeignKey(
                        name: "fk_message_attachment_message_message_id",
                        column: x => x.message_id,
                        principalSchema: "Crm",
                        principalTable: "Message",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MessageUser",
                schema: "Crm",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    message_id = table.Column<int>(type: "integer", nullable: false),
                    to_user_id = table.Column<int>(type: "integer", nullable: false),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    is_pin = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_message_user", x => x.id);
                    table.ForeignKey(
                        name: "fk_message_user_message_message_id",
                        column: x => x.message_id,
                        principalSchema: "Crm",
                        principalTable: "Message",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_message_user_user_to_user_id",
                        column: x => x.to_user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PageTag",
                schema: "Cms",
                columns: table => new
                {
                    page_id = table.Column<int>(type: "integer", nullable: false),
                    tag_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_page_tag", x => new { x.tag_id, x.page_id });
                    table.ForeignKey(
                        name: "fk_page_tag_page_page_id",
                        column: x => x.page_id,
                        principalSchema: "Cms",
                        principalTable: "Page",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_page_tag_tag_tag_id",
                        column: x => x.tag_id,
                        principalSchema: "Cms",
                        principalTable: "Tag",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ArticleTag",
                schema: "Cms",
                columns: table => new
                {
                    article_id = table.Column<int>(type: "integer", nullable: false),
                    tag_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_article_tag", x => new { x.tag_id, x.article_id });
                    table.ForeignKey(
                        name: "fk_article_tag_article_article_id",
                        column: x => x.article_id,
                        principalSchema: "Cms",
                        principalTable: "Article",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_article_tag_tag_tag_id",
                        column: x => x.tag_id,
                        principalSchema: "Cms",
                        principalTable: "Tag",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ArticleTopic",
                schema: "Cms",
                columns: table => new
                {
                    article_id = table.Column<int>(type: "integer", nullable: false),
                    topic_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_article_topic", x => new { x.topic_id, x.article_id });
                    table.ForeignKey(
                        name: "fk_article_topic_article_article_id",
                        column: x => x.article_id,
                        principalSchema: "Cms",
                        principalTable: "Article",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_article_topic_topic_topic_id",
                        column: x => x.topic_id,
                        principalSchema: "Cms",
                        principalTable: "Topic",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "discount_category",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    discount_id = table.Column<int>(type: "integer", nullable: false),
                    category_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_discount_category", x => x.id);
                    table.ForeignKey(
                        name: "fk_discount_category_category_category_id",
                        column: x => x.category_id,
                        principalSchema: "Sale",
                        principalTable: "Category",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_discount_category_discount_discount_id",
                        column: x => x.discount_id,
                        principalSchema: "Sale",
                        principalTable: "Discount",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "discount_manufacturer",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    discount_id = table.Column<int>(type: "integer", nullable: false),
                    manufacturer_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_discount_manufacturer", x => x.id);
                    table.ForeignKey(
                        name: "fk_discount_manufacturer_discount_discount_id",
                        column: x => x.discount_id,
                        principalSchema: "Sale",
                        principalTable: "Discount",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_discount_manufacturer_manufacturer_manufacturer_id",
                        column: x => x.manufacturer_id,
                        principalSchema: "Sale",
                        principalTable: "Manufacturer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "discount_product",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    discount_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_discount_product", x => x.id);
                    table.ForeignKey(
                        name: "fk_discount_product_discount_discount_id",
                        column: x => x.discount_id,
                        principalSchema: "Sale",
                        principalTable: "Discount",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_discount_product_product_product_id",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductBundle",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    bundle_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product_Bundle_Mapping", x => x.id);
                    table.ForeignKey(
                        name: "FK_ProductBundle_Bundle",
                        column: x => x.bundle_id,
                        principalSchema: "Sale",
                        principalTable: "Bundle",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductBundle_Product",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductCategory",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    category_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product_Category_Mapping", x => x.id);
                    table.ForeignKey(
                        name: "FK_ProductCategory_Category",
                        column: x => x.category_id,
                        principalSchema: "Sale",
                        principalTable: "Category",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductCategory_Product",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductImage",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    image_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product_Image_Mapping", x => x.id);
                    table.ForeignKey(
                        name: "FK_ProductImage_Product",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_image_file_upload_image_id",
                        column: x => x.image_id,
                        principalSchema: "FS",
                        principalTable: "FileUpload",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ProductManufacturer",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    manufacturer_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product_Manufacturer_Mapping", x => x.id);
                    table.ForeignKey(
                        name: "FK_ProductManufacturer_Manufacturer",
                        column: x => x.manufacturer_id,
                        principalSchema: "Sale",
                        principalTable: "Manufacturer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductManufacturer_Product",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductProductTag",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_tag_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_product_tag", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_product_tag_product_product_id",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_product_product_tag_product_tag_product_tag_id",
                        column: x => x.product_tag_id,
                        principalSchema: "Sale",
                        principalTable: "ProductTag",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductReview",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    is_approved = table.Column<bool>(type: "boolean", nullable: false),
                    review_text = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    reply_text = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    customer_notified_of_reply = table.Column<bool>(type: "boolean", nullable: false),
                    rating = table.Column<int>(type: "integer", nullable: false),
                    helpful_yes_total = table.Column<int>(type: "integer", nullable: false),
                    helpful_no_total = table.Column<int>(type: "integer", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_review", x => x.id);
                    table.ForeignKey(
                        name: "FK_ProductReview_Product",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductReview_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductVariant",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sku = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    sell_price = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    old_sell_price = table.Column<decimal>(type: "numeric(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_variant", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_variant_product_product_id",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RelatedProduct",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id1 = table.Column<int>(type: "integer", nullable: false),
                    product_id2 = table.Column<int>(type: "integer", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_related_product", x => x.id);
                    table.ForeignKey(
                        name: "FK_RelatedProduct1Navigation",
                        column: x => x.product_id1,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RelatedProduct2Navigation",
                        column: x => x.product_id2,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductProductAttribute",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    attribute_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product_Attribute_Mapping", x => x.id);
                    table.ForeignKey(
                        name: "FK_ProductAttribute_Attribute",
                        column: x => x.attribute_id,
                        principalSchema: "Sale",
                        principalTable: "ProductAttribute",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductAttribute_Product",
                        column: x => x.product_id,
                        principalSchema: "Sale",
                        principalTable: "Product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductReviewHelpfulness",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    product_review_id = table.Column<int>(type: "integer", nullable: false),
                    was_helpful = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_review_helpfulness", x => x.id);
                    table.ForeignKey(
                        name: "FK_ProductReviewHelpfulness_ProductReview",
                        column: x => x.product_review_id,
                        principalSchema: "Sale",
                        principalTable: "ProductReview",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductReviewHelpfulness_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductInventory",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    variant_id = table.Column<int>(type: "integer", nullable: false),
                    stock_quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    reserved_quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    created_datetime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_inventory", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_inventory_product_variant_variant_id",
                        column: x => x.variant_id,
                        principalSchema: "Sale",
                        principalTable: "ProductVariant",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductVariantAttribute",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    variant_id = table.Column<int>(type: "integer", nullable: false),
                    attribute_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_variant_attribute", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_variant_attribute_product_attribute_attribute_id",
                        column: x => x.attribute_id,
                        principalSchema: "Sale",
                        principalTable: "ProductAttribute",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_product_variant_attribute_product_variant_variant_id",
                        column: x => x.variant_id,
                        principalSchema: "Sale",
                        principalTable: "ProductVariant",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShoppingCartItem",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    product_variant_id = table.Column<int>(type: "integer", nullable: false),
                    shopping_cart_type_id = table.Column<byte>(type: "smallint", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shopping_cart_item", x => x.id);
                    table.ForeignKey(
                        name: "FK_ShoppingCartItem_ProductVariant",
                        column: x => x.product_variant_id,
                        principalSchema: "Sale",
                        principalTable: "ProductVariant",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShoppingCartItem_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductInventoryTransaction",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_inventory_id = table.Column<int>(type: "integer", nullable: false),
                    transaction_type = table.Column<int>(type: "integer", nullable: false),
                    stock_quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    reserved_quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    created_datetime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_inventory_transaction", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_inventory_transaction_product_inventory_product_invent",
                        column: x => x.product_inventory_id,
                        principalSchema: "Sale",
                        principalTable: "ProductInventory",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "CreditTopUp",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    currency_type = table.Column<int>(type: "integer", nullable: false),
                    payment_status_id = table.Column<int>(type: "integer", nullable: false),
                    payment_id = table.Column<int>(type: "integer", nullable: true),
                    payment_date_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    customer_ip = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_top_up", x => x.id);
                    table.ForeignKey(
                        name: "FK_CreditTopUp_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GiftCard",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    initial_value = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    remaining_value = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    currency_type = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    purchased_by_user_id = table.Column<int>(type: "integer", nullable: false),
                    purchase_id = table.Column<int>(type: "integer", nullable: true),
                    recipient_email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    recipient_message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    redeemed_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    redeemed_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    expires_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gift_card", x => x.id);
                    table.ForeignKey(
                        name: "FK_GiftCard_Purchaser",
                        column: x => x.purchased_by_user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GiftCard_Redeemer",
                        column: x => x.redeemed_by_user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GiftCardPurchase",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    currency_type = table.Column<int>(type: "integer", nullable: false),
                    payment_status_id = table.Column<int>(type: "integer", nullable: false),
                    payment_id = table.Column<int>(type: "integer", nullable: true),
                    payment_date_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    recipient_email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    recipient_message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    issued_gift_card_id = table.Column<int>(type: "integer", nullable: true),
                    customer_ip = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gift_card_purchase", x => x.id);
                    table.ForeignKey(
                        name: "FK_GiftCardPurchase_IssuedGiftCard",
                        column: x => x.issued_gift_card_id,
                        principalSchema: "Sale",
                        principalTable: "GiftCard",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_GiftCardPurchase_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Order",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:IdentitySequenceOptions", "'12345', '1', '', '', 'False', '1'")
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    shipment_id = table.Column<int>(type: "integer", nullable: true),
                    address_id = table.Column<int>(type: "integer", nullable: true),
                    address_snapshot = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    recipient_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    recipient_email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    recipient_phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    shipping_method_id = table.Column<byte>(type: "smallint", nullable: true),
                    pay_shipping_now = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    order_status_id = table.Column<int>(type: "integer", nullable: false),
                    shipping_status_id = table.Column<int>(type: "integer", nullable: false),
                    payment_status_id = table.Column<int>(type: "integer", nullable: false),
                    payment_method_id = table.Column<byte>(type: "smallint", nullable: false),
                    user_currency_type = table.Column<int>(type: "integer", nullable: false),
                    shipping_tax = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    shipping_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    shipping_amount_tax = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    tax_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    final_price = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    store_credit_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    gift_wrap = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    gift_wrap_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    refunded_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    customer_ip = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    payment_id = table.Column<int>(type: "integer", nullable: true),
                    allow_storing_credit_card_number = table.Column<bool>(type: "boolean", nullable: false),
                    deleted = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order", x => x.id);
                    table.ForeignKey(
                        name: "FK_Order_Address",
                        column: x => x.address_id,
                        principalSchema: "Sale",
                        principalTable: "Address",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_Order_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderDiscount",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    discount_id = table.Column<int>(type: "integer", nullable: false),
                    order_id = table.Column<int>(type: "integer", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_discount", x => x.id);
                    table.ForeignKey(
                        name: "FK_OrderDiscount_Discount",
                        column: x => x.discount_id,
                        principalSchema: "Sale",
                        principalTable: "Discount",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderDiscount_Order",
                        column: x => x.order_id,
                        principalSchema: "Sale",
                        principalTable: "Order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItem",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<int>(type: "integer", nullable: false),
                    product_variant_id = table.Column<int>(type: "integer", nullable: false),
                    discount_id = table.Column<int>(type: "integer", nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    total_price = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    total_price_tax = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_item", x => x.id);
                    table.ForeignKey(
                        name: "FK_OrderItem_Order",
                        column: x => x.order_id,
                        principalSchema: "Sale",
                        principalTable: "Order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductVariant_ProductId_Product_Id",
                        column: x => x.product_variant_id,
                        principalSchema: "Sale",
                        principalTable: "ProductVariant",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_order_item_discount_discount_id",
                        column: x => x.discount_id,
                        principalSchema: "Sale",
                        principalTable: "Discount",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "OrderNote",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    order_id = table.Column<int>(type: "integer", nullable: false),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    display_to_customer = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_note", x => x.id);
                    table.ForeignKey(
                        name: "FK_OrderNote_Order",
                        column: x => x.order_id,
                        principalSchema: "Sale",
                        principalTable: "Order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderNote_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderReturnRequest",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    customer_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    admin_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    requested_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    approved_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    processed_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    processed_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_return_request", x => x.id);
                    table.ForeignKey(
                        name: "FK_OrderReturnRequest_Order",
                        column: x => x.order_id,
                        principalSchema: "Sale",
                        principalTable: "Order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderReturnRequest_ProcessedBy",
                        column: x => x.processed_by_user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderReturnRequest_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Payment",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    purpose = table.Column<byte>(type: "smallint", nullable: false),
                    order_id = table.Column<int>(type: "integer", nullable: true),
                    credit_top_up_id = table.Column<int>(type: "integer", nullable: true),
                    gift_card_purchase_id = table.Column<int>(type: "integer", nullable: true),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    transaction_tracking_code = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    payment_tracking_code = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    payment_date_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    payment_type_id = table.Column<byte>(type: "smallint", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: true),
                    deleted = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false),
                    card_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    card_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    card_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    masked_credit_card_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    card_cvv2 = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    card_expiration_month = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    card_expiration_year = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringPayment", x => x.id);
                    table.ForeignKey(
                        name: "FK_Payment_CreditTopUp",
                        column: x => x.credit_top_up_id,
                        principalSchema: "Sale",
                        principalTable: "CreditTopUp",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payment_GiftCardPurchase",
                        column: x => x.gift_card_purchase_id,
                        principalSchema: "Sale",
                        principalTable: "GiftCardPurchase",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payment_Order",
                        column: x => x.order_id,
                        principalSchema: "Sale",
                        principalTable: "Order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payment_User",
                        column: x => x.user_id,
                        principalSchema: "Auth",
                        principalTable: "User",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Shipment",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<int>(type: "integer", nullable: false),
                    tracking_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    shipping_address_snapshot = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    total_weight = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                    shipped_date_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    delivery_date_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    ready_for_pickup_date_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: true),
                    recipient_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    phone_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    admin_comment = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shipment", x => x.id);
                    table.ForeignKey(
                        name: "FK_Shipment_Order",
                        column: x => x.order_id,
                        principalSchema: "Sale",
                        principalTable: "Order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderReturnItem",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_return_request_id = table.Column<int>(type: "integer", nullable: false),
                    order_item_id = table.Column<int>(type: "integer", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_refund_amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_return_item", x => x.id);
                    table.ForeignKey(
                        name: "FK_OrderReturnItem_OrderItem",
                        column: x => x.order_item_id,
                        principalSchema: "Sale",
                        principalTable: "OrderItem",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderReturnItem_Return",
                        column: x => x.order_return_request_id,
                        principalSchema: "Sale",
                        principalTable: "OrderReturnRequest",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StoreCreditTransaction",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_credit_account_id = table.Column<int>(type: "integer", nullable: false),
                    transaction_type = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    available_balance_after = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    reserved_balance_after = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    gift_card_id = table.Column<int>(type: "integer", nullable: true),
                    credit_top_up_id = table.Column<int>(type: "integer", nullable: true),
                    order_id = table.Column<int>(type: "integer", nullable: true),
                    order_return_request_id = table.Column<int>(type: "integer", nullable: true),
                    credit_withdrawal_request_id = table.Column<int>(type: "integer", nullable: true),
                    reference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp(6) with time zone", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_store_credit_transaction", x => x.id);
                    table.ForeignKey(
                        name: "FK_StoreCreditTransaction_Account",
                        column: x => x.store_credit_account_id,
                        principalSchema: "Sale",
                        principalTable: "StoreCreditAccount",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StoreCreditTransaction_CreditTopUp",
                        column: x => x.credit_top_up_id,
                        principalSchema: "Sale",
                        principalTable: "CreditTopUp",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StoreCreditTransaction_GiftCard",
                        column: x => x.gift_card_id,
                        principalSchema: "Sale",
                        principalTable: "GiftCard",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StoreCreditTransaction_Order",
                        column: x => x.order_id,
                        principalSchema: "Sale",
                        principalTable: "Order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StoreCreditTransaction_Return",
                        column: x => x.order_return_request_id,
                        principalSchema: "Sale",
                        principalTable: "OrderReturnRequest",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StoreCreditTransaction_Withdrawal",
                        column: x => x.credit_withdrawal_request_id,
                        principalSchema: "Sale",
                        principalTable: "CreditWithdrawalRequest",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShipmentItem",
                schema: "Sale",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    shipment_id = table.Column<int>(type: "integer", nullable: false),
                    order_item_id = table.Column<int>(type: "integer", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shipment_item", x => x.id);
                    table.ForeignKey(
                        name: "FK_ShipmentItem_OrderItem",
                        column: x => x.order_item_id,
                        principalSchema: "Sale",
                        principalTable: "OrderItem",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShipmentItem_Shipment",
                        column: x => x.shipment_id,
                        principalSchema: "Sale",
                        principalTable: "Shipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "Bundle",
                columns: new[] { "id", "created_on_utc", "description", "display_order", "name", "show_on_homepage" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "همه وسایل تابستانه مورد نیاز", 1, "بسته بندی وسایل تابستانه", true },
                    { 2, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "عالی برای استفاده روزانه و آخر هفته", 2, "بسته بندی روزانه غیررسمی", true },
                    { 3, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "لایه های گرم برای فصل سرد", 3, "بسته بندی زمستانی گرم", true },
                    { 4, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "سرگرم کننده و کاربردی برای کوچولوها", 4, "بسته بندی ماجراجویی کودکان", true }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "Category",
                columns: new[] { "id", "color", "created_on_utc", "deleted", "description", "display_order", "image_preview_id", "key", "meta_description", "meta_keywords", "meta_title", "name", "parent_category_id", "published", "show_on_homepage", "updated_on_utc" },
                values: new object[,]
                {
                    { 1, "#E91E63", new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "لباس زنانه", 1, null, "womens-clothing", "لباس زنانه برای همه occasions", "لباس زنانه, لباس زنانه, دامن, تیشرت", "لباس زنانه", "لباس زنانه", null, true, true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 2, "#1565C0", new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "لباس مردانه", 2, null, "mens-clothing", "لباس مردانه مدرن", "لباس مردانه, شلوار, پیراهن, کت", "لباس مردانه", "لباس مردانه", null, true, true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 3, "#9C27B0", new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "لباس کودکان", 3, null, "kids-clothing", "لباس کودکان شیک", "لباس کودکان, لباس بچه, لباس خردسال", "لباس کودکان", "لباس کودکان", null, true, true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 4, "#4CAF50", new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "کفش", 4, null, "footwear", "کفش و ساندل", "کفش, ساندل, بوت", "کفش", "کفش", null, true, true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 5, "#FF9800", new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "لوازم جانبی", 5, null, "accessories", "کلاه, روسری, کمربند", "لوازم جانبی, کلاه, روسری", "لوازم جانبی", "لوازم جانبی", null, true, true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 6, "#2196F3", new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "لباس ورزشی", 6, null, "activewear", "لباس ورزشی و تناسب اندام", "لباس ورزشی, لباس ورزشی, لباس تمرین", "لباس ورزشی", "لباس ورزشی", null, true, true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "Country",
                columns: new[] { "id", "allows_billing", "allows_shipping", "display_order", "limited_to_stores", "name", "numeric_iso_code", "published", "subject_to_vat", "three_letter_iso_code", "two_letter_iso_code" },
                values: new object[,]
                {
                    { 1, true, true, 100, false, "Afghanistan", 4, false, false, "AFG", "AF" },
                    { 2, true, true, 100, false, "Åland Islands", 248, false, false, "ALA", "AX" },
                    { 3, true, true, 100, false, "Albania", 8, false, false, "ALB", "AL" },
                    { 4, true, true, 100, false, "Algeria", 12, false, false, "DZA", "DZ" },
                    { 5, true, true, 100, false, "American Samoa", 16, false, false, "ASM", "AS" },
                    { 6, true, true, 100, false, "Andorra", 20, false, false, "AND", "AD" },
                    { 7, true, true, 100, false, "Angola", 24, false, false, "AGO", "AO" },
                    { 8, true, true, 100, false, "Anguilla", 660, false, false, "AIA", "AI" },
                    { 9, true, true, 100, false, "Antarctica", 10, false, false, "ATA", "AQ" },
                    { 10, true, true, 100, false, "Antigua and Barbuda", 28, false, false, "ATG", "AG" },
                    { 11, true, true, 100, false, "Argentina", 32, false, false, "ARG", "AR" },
                    { 12, true, true, 100, false, "Armenia", 51, false, false, "ARM", "AM" },
                    { 13, true, true, 100, false, "Aruba", 533, false, false, "ABW", "AW" },
                    { 14, true, true, 100, false, "Australia", 36, false, false, "AUS", "AU" },
                    { 15, true, true, 100, false, "Austria", 40, false, true, "AUT", "AT" },
                    { 16, true, true, 100, false, "Azerbaijan", 31, false, false, "AZE", "AZ" },
                    { 17, true, true, 100, false, "Bahamas", 44, false, false, "BHS", "BS" },
                    { 18, true, true, 100, false, "Bahrain", 48, false, false, "BHR", "BH" },
                    { 19, true, true, 100, false, "Bangladesh", 50, false, false, "BGD", "BD" },
                    { 20, true, true, 100, false, "Barbados", 52, false, false, "BRB", "BB" },
                    { 21, true, true, 100, false, "Belarus", 112, false, false, "BLR", "BY" },
                    { 22, true, true, 100, false, "Belgium", 56, false, true, "BEL", "BE" },
                    { 23, true, true, 100, false, "Belize", 84, false, false, "BLZ", "BZ" },
                    { 24, true, true, 100, false, "Benin", 204, false, false, "BEN", "BJ" },
                    { 25, true, true, 100, false, "Bermuda", 60, false, false, "BMU", "BM" },
                    { 26, true, true, 100, false, "Bhutan", 64, false, false, "BTN", "BT" },
                    { 27, true, true, 100, false, "Bolivia (Plurinational State of)", 68, false, false, "BOL", "BO" },
                    { 28, true, true, 100, false, "Bonaire, Sint Eustatius and Saba", 535, false, false, "BES", "BQ" },
                    { 29, true, true, 100, false, "Bosnia and Herzegovina", 70, false, false, "BIH", "BA" },
                    { 30, true, true, 100, false, "Botswana", 72, false, false, "BWA", "BW" },
                    { 31, true, true, 100, false, "Bouvet Island", 74, false, false, "BVT", "BV" },
                    { 32, true, true, 100, false, "Brazil", 76, false, false, "BRA", "BR" },
                    { 33, true, true, 100, false, "British Indian Ocean Territory", 86, false, false, "IOT", "IO" },
                    { 34, true, true, 100, false, "Brunei Darussalam", 96, false, false, "BRN", "BN" },
                    { 35, true, true, 100, false, "Bulgaria", 100, false, true, "BGR", "BG" },
                    { 36, true, true, 100, false, "Burkina Faso", 854, false, false, "BFA", "BF" },
                    { 37, true, true, 100, false, "Burundi", 108, false, false, "BDI", "BI" },
                    { 38, true, true, 100, false, "Cabo Verde", 132, false, false, "CPV", "CV" },
                    { 39, true, true, 100, false, "Cambodia", 116, false, false, "KHM", "KH" },
                    { 40, true, true, 100, false, "Cameroon", 120, false, false, "CMR", "CM" },
                    { 41, true, true, 100, false, "Canada", 124, false, false, "CAN", "CA" },
                    { 42, true, true, 100, false, "Cayman Islands", 136, false, false, "CYM", "KY" },
                    { 43, true, true, 100, false, "Central African Republic", 140, false, false, "CAF", "CF" },
                    { 44, true, true, 100, false, "Chad", 148, false, false, "TCD", "TD" },
                    { 45, true, true, 100, false, "Chile", 152, false, false, "CHL", "CL" },
                    { 46, true, true, 100, false, "China", 156, false, false, "CHN", "CN" },
                    { 47, true, true, 100, false, "Christmas Island", 162, false, false, "CXR", "CX" },
                    { 48, true, true, 100, false, "Cocos (Keeling) Islands", 166, false, false, "CCK", "CC" },
                    { 49, true, true, 100, false, "Colombia", 170, false, false, "COL", "CO" },
                    { 50, true, true, 100, false, "Comoros", 174, false, false, "COM", "KM" },
                    { 51, true, true, 100, false, "Congo", 178, false, false, "COG", "CG" },
                    { 52, true, true, 100, false, "Congo (Democratic Republic of the)", 180, false, false, "COD", "CD" },
                    { 53, true, true, 100, false, "Cook Islands", 184, false, false, "COK", "CK" },
                    { 54, true, true, 100, false, "Costa Rica", 188, false, false, "CRI", "CR" },
                    { 55, true, true, 100, false, "Côte d'Ivoire", 384, false, false, "CIV", "CI" },
                    { 56, true, true, 100, false, "Croatia", 191, false, true, "HRV", "HR" },
                    { 57, true, true, 100, false, "Cuba", 192, false, false, "CUB", "CU" },
                    { 58, true, true, 100, false, "Curaçao", 531, false, false, "CUW", "CW" },
                    { 59, true, true, 100, false, "Cyprus", 196, false, true, "CYP", "CY" },
                    { 60, true, true, 100, false, "Czechia", 203, false, true, "CZE", "CZ" },
                    { 61, true, true, 100, false, "Denmark", 208, false, true, "DNK", "DK" },
                    { 62, true, true, 100, false, "Djibouti", 262, false, false, "DJI", "DJ" },
                    { 63, true, true, 100, false, "Dominica", 212, false, false, "DMA", "DM" },
                    { 64, true, true, 100, false, "Dominican Republic", 214, false, false, "DOM", "DO" },
                    { 65, true, true, 100, false, "Ecuador", 218, false, false, "ECU", "EC" },
                    { 66, true, true, 100, false, "Egypt", 818, false, false, "EGY", "EG" },
                    { 67, true, true, 100, false, "El Salvador", 222, false, false, "SLV", "SV" },
                    { 68, true, true, 100, false, "Equatorial Guinea", 226, false, false, "GNQ", "GQ" },
                    { 69, true, true, 100, false, "Eritrea", 232, false, false, "ERI", "ER" },
                    { 70, true, true, 100, false, "Estonia", 233, false, true, "EST", "EE" },
                    { 71, true, true, 100, false, "Eswatini", 748, false, false, "SWZ", "SZ" },
                    { 72, true, true, 100, false, "Ethiopia", 231, false, false, "ETH", "ET" },
                    { 73, true, true, 100, false, "Falkland Islands (Malvinas)", 238, false, false, "FLK", "FK" },
                    { 74, true, true, 100, false, "Faroe Islands", 234, false, false, "FRO", "FO" },
                    { 75, true, true, 100, false, "Fiji", 242, false, false, "FJI", "FJ" },
                    { 76, true, true, 100, false, "Finland", 246, false, true, "FIN", "FI" },
                    { 77, true, true, 100, false, "France", 250, false, true, "FRA", "FR" },
                    { 78, true, true, 100, false, "French Guiana", 254, false, false, "GUF", "GF" },
                    { 79, true, true, 100, false, "French Polynesia", 258, false, false, "PYF", "PF" },
                    { 80, true, true, 100, false, "French Southern Territories", 260, false, false, "ATF", "TF" },
                    { 81, true, true, 100, false, "Gabon", 266, false, false, "GAB", "GA" },
                    { 82, true, true, 100, false, "Gambia", 270, false, false, "GMB", "GM" },
                    { 83, true, true, 100, false, "Georgia", 268, false, false, "GEO", "GE" },
                    { 84, true, true, 100, false, "Germany", 276, false, true, "DEU", "DE" },
                    { 85, true, true, 100, false, "Ghana", 288, false, false, "GHA", "GH" },
                    { 86, true, true, 100, false, "Gibraltar", 292, false, false, "GIB", "GI" },
                    { 87, true, true, 100, false, "Greece", 300, false, true, "GRC", "GR" },
                    { 88, true, true, 100, false, "Greenland", 304, false, false, "GRL", "GL" },
                    { 89, true, true, 100, false, "Grenada", 308, false, false, "GRD", "GD" },
                    { 90, true, true, 100, false, "Guadeloupe", 312, false, false, "GLP", "GP" },
                    { 91, true, true, 100, false, "Guam", 316, false, false, "GUM", "GU" },
                    { 92, true, true, 100, false, "Guatemala", 320, false, false, "GTM", "GT" },
                    { 93, true, true, 100, false, "Guernsey", 831, false, false, "GGY", "GG" },
                    { 94, true, true, 100, false, "Guinea", 324, false, false, "GIN", "GN" },
                    { 95, true, true, 100, false, "Guinea-Bissau", 624, false, false, "GNB", "GW" },
                    { 96, true, true, 100, false, "Guyana", 328, false, false, "GUY", "GY" },
                    { 97, true, true, 100, false, "Haiti", 332, false, false, "HTI", "HT" },
                    { 98, true, true, 100, false, "Heard Island and McDonald Islands", 334, false, false, "HMD", "HM" },
                    { 99, true, true, 100, false, "Holy See", 336, false, false, "VAT", "VA" },
                    { 100, true, true, 100, false, "Iran", 364, true, false, "IRN", "IR" },
                    { 101, true, true, 100, false, "Hong Kong", 344, false, false, "HKG", "HK" },
                    { 102, true, true, 100, false, "Hungary", 348, false, true, "HUN", "HU" },
                    { 103, true, true, 100, false, "Iceland", 352, false, false, "ISL", "IS" },
                    { 104, true, true, 100, false, "India", 356, false, false, "IND", "IN" },
                    { 105, true, true, 100, false, "Indonesia", 360, false, false, "IDN", "ID" },
                    { 106, true, true, 100, false, "Honduras", 340, false, false, "HND", "HN" },
                    { 107, true, true, 100, false, "Iraq", 368, false, false, "IRQ", "IQ" },
                    { 108, true, true, 100, false, "Ireland", 372, false, true, "IRL", "IE" },
                    { 109, true, true, 100, false, "Isle of Man", 833, false, false, "IMN", "IM" },
                    { 110, true, true, 100, false, "Israel", 376, false, false, "ISR", "IL" },
                    { 111, true, true, 100, false, "Italy", 380, false, true, "ITA", "IT" },
                    { 112, true, true, 100, false, "Jamaica", 388, false, false, "JAM", "JM" },
                    { 113, true, true, 100, false, "Japan", 392, false, false, "JPN", "JP" },
                    { 114, true, true, 100, false, "Jersey", 832, false, false, "JEY", "JE" },
                    { 115, true, true, 100, false, "Jordan", 400, false, false, "JOR", "JO" },
                    { 116, true, true, 100, false, "Kazakhstan", 398, false, false, "KAZ", "KZ" },
                    { 117, true, true, 100, false, "Kenya", 404, false, false, "KEN", "KE" },
                    { 118, true, true, 100, false, "Kiribati", 296, false, false, "KIR", "KI" },
                    { 119, true, true, 100, false, "Korea (Democratic People's Republic of)", 408, false, false, "PRK", "KP" },
                    { 120, true, true, 100, false, "Korea (Republic of)", 410, false, false, "KOR", "KR" },
                    { 121, true, true, 100, false, "Kuwait", 414, false, false, "KWT", "KW" },
                    { 122, true, true, 100, false, "Kyrgyzstan", 417, false, false, "KGZ", "KG" },
                    { 123, true, true, 100, false, "Lao People's Democratic Republic", 418, false, false, "LAO", "LA" },
                    { 124, true, true, 100, false, "Latvia", 428, false, true, "LVA", "LV" },
                    { 125, true, true, 100, false, "Lebanon", 422, false, false, "LBN", "LB" },
                    { 126, true, true, 100, false, "Lesotho", 426, false, false, "LSO", "LS" },
                    { 127, true, true, 100, false, "Liberia", 430, false, false, "LBR", "LR" },
                    { 128, true, true, 100, false, "Libya", 434, false, false, "LBY", "LY" },
                    { 129, true, true, 100, false, "Liechtenstein", 438, false, false, "LIE", "LI" },
                    { 130, true, true, 100, false, "Lithuania", 440, false, true, "LTU", "LT" },
                    { 131, true, true, 100, false, "Luxembourg", 442, false, true, "LUX", "LU" },
                    { 132, true, true, 100, false, "Macao", 446, false, false, "MAC", "MO" },
                    { 133, true, true, 100, false, "North Macedonia", 807, false, false, "MKD", "MK" },
                    { 134, true, true, 100, false, "Madagascar", 450, false, false, "MDG", "MG" },
                    { 135, true, true, 100, false, "Malawi", 454, false, false, "MWI", "MW" },
                    { 136, true, true, 100, false, "Malaysia", 458, false, false, "MYS", "MY" },
                    { 137, true, true, 100, false, "Maldives", 462, false, false, "MDV", "MV" },
                    { 138, true, true, 100, false, "Mali", 466, false, false, "MLI", "ML" },
                    { 139, true, true, 100, false, "Malta", 470, false, true, "MLT", "MT" },
                    { 140, true, true, 100, false, "Marshall Islands", 584, false, false, "MHL", "MH" },
                    { 141, true, true, 100, false, "Martinique", 474, false, false, "MTQ", "MQ" },
                    { 142, true, true, 100, false, "Mauritania", 478, false, false, "MRT", "MR" },
                    { 143, true, true, 100, false, "Mauritius", 480, false, false, "MUS", "MU" },
                    { 144, true, true, 100, false, "Mayotte", 175, false, false, "MYT", "YT" },
                    { 145, true, true, 100, false, "Mexico", 484, false, false, "MEX", "MX" },
                    { 146, true, true, 100, false, "Micronesia (Federated States of)", 583, false, false, "FSM", "FM" },
                    { 147, true, true, 100, false, "Moldova (Republic of)", 498, false, false, "MDA", "MD" },
                    { 148, true, true, 100, false, "Monaco", 492, false, false, "MCO", "MC" },
                    { 149, true, true, 100, false, "Mongolia", 496, false, false, "MNG", "MN" },
                    { 150, true, true, 100, false, "Montenegro", 499, false, false, "MNE", "ME" },
                    { 151, true, true, 100, false, "Montserrat", 500, false, false, "MSR", "MS" },
                    { 152, true, true, 100, false, "Morocco", 504, false, false, "MAR", "MA" },
                    { 153, true, true, 100, false, "Mozambique", 508, false, false, "MOZ", "MZ" },
                    { 154, true, true, 100, false, "Myanmar", 104, false, false, "MMR", "MM" },
                    { 155, true, true, 100, false, "Namibia", 516, false, false, "NAM", "NA" },
                    { 156, true, true, 100, false, "Nauru", 520, false, false, "NRU", "NR" },
                    { 157, true, true, 100, false, "Nepal", 524, false, false, "NPL", "NP" },
                    { 158, true, true, 100, false, "Netherlands", 528, false, true, "NLD", "NL" },
                    { 159, true, true, 100, false, "New Caledonia", 540, false, false, "NCL", "NC" },
                    { 160, true, true, 100, false, "New Zealand", 554, false, false, "NZL", "NZ" },
                    { 161, true, true, 100, false, "Nicaragua", 558, false, false, "NIC", "NI" },
                    { 162, true, true, 100, false, "Niger", 562, false, false, "NER", "NE" },
                    { 163, true, true, 100, false, "Nigeria", 566, false, false, "NGA", "NG" },
                    { 164, true, true, 100, false, "Niue", 570, false, false, "NIU", "NU" },
                    { 165, true, true, 100, false, "Norfolk Island", 574, false, false, "NFK", "NF" },
                    { 166, true, true, 100, false, "Northern Mariana Islands", 580, false, false, "MNP", "MP" },
                    { 167, true, true, 100, false, "Norway", 578, false, false, "NOR", "NO" },
                    { 168, true, true, 100, false, "Oman", 512, false, false, "OMN", "OM" },
                    { 169, true, true, 100, false, "Pakistan", 586, false, false, "PAK", "PK" },
                    { 170, true, true, 100, false, "Palau", 585, false, false, "PLW", "PW" },
                    { 171, true, true, 100, false, "Palestine, State of", 275, false, false, "PSE", "PS" },
                    { 172, true, true, 100, false, "Panama", 591, false, false, "PAN", "PA" },
                    { 173, true, true, 100, false, "Papua New Guinea", 598, false, false, "PNG", "PG" },
                    { 174, true, true, 100, false, "Paraguay", 600, false, false, "PRY", "PY" },
                    { 175, true, true, 100, false, "Peru", 604, false, false, "PER", "PE" },
                    { 176, true, true, 100, false, "Philippines", 608, false, false, "PHL", "PH" },
                    { 177, true, true, 100, false, "Pitcairn", 612, false, false, "PCN", "PN" },
                    { 178, true, true, 100, false, "Poland", 616, false, true, "POL", "PL" },
                    { 179, true, true, 100, false, "Portugal", 620, false, true, "PRT", "PT" },
                    { 180, true, true, 100, false, "Puerto Rico", 630, false, false, "PRI", "PR" },
                    { 181, true, true, 100, false, "Qatar", 634, false, false, "QAT", "QA" },
                    { 182, true, true, 100, false, "Réunion", 638, false, false, "REU", "RE" },
                    { 183, true, true, 100, false, "Romania", 642, false, true, "ROU", "RO" },
                    { 184, true, true, 100, false, "Russian Federation", 643, false, false, "RUS", "RU" },
                    { 185, true, true, 100, false, "Rwanda", 646, false, false, "RWA", "RW" },
                    { 186, true, true, 100, false, "Saint Barthélemy", 652, false, false, "BLM", "BL" },
                    { 187, true, true, 100, false, "Saint Helena, Ascension and Tristan da Cunha", 654, false, false, "SHN", "SH" },
                    { 188, true, true, 100, false, "Saint Kitts and Nevis", 659, false, false, "KNA", "KN" },
                    { 189, true, true, 100, false, "Saint Lucia", 662, false, false, "LCA", "LC" },
                    { 190, true, true, 100, false, "Saint Martin (French part)", 663, false, false, "MAF", "MF" },
                    { 191, true, true, 100, false, "Saint Pierre and Miquelon", 666, false, false, "SPM", "PM" },
                    { 192, true, true, 100, false, "Saint Vincent and the Grenadines", 670, false, false, "VCT", "VC" },
                    { 193, true, true, 100, false, "Samoa", 882, false, false, "WSM", "WS" },
                    { 194, true, true, 100, false, "San Marino", 674, false, false, "SMR", "SP" },
                    { 195, true, true, 100, false, "Sao Tome and Principe", 678, false, false, "STP", "ST" },
                    { 196, true, true, 100, false, "Saudi Arabia", 682, false, false, "SAU", "SA" },
                    { 197, true, true, 100, false, "Senegal", 686, false, false, "SEN", "SN" },
                    { 198, true, true, 100, false, "Serbia", 688, false, false, "SRB", "RS" },
                    { 199, true, true, 100, false, "Seychelles", 690, false, false, "SYC", "SC" },
                    { 200, true, true, 100, false, "Sierra Leone", 694, false, false, "SLE", "SL" },
                    { 201, true, true, 100, false, "Singapore", 702, false, false, "SGP", "SG" },
                    { 202, true, true, 100, false, "Sint Maarten (Dutch part)", 534, false, false, "SXM", "SX" },
                    { 203, true, true, 100, false, "Slovakia", 703, false, true, "SVK", "SK" },
                    { 204, true, true, 100, false, "Slovenia", 705, false, true, "SVN", "SI" },
                    { 205, true, true, 100, false, "Solomon Islands", 90, false, false, "SLB", "SB" },
                    { 206, true, true, 100, false, "Somalia", 706, false, false, "SOM", "SO" },
                    { 207, true, true, 100, false, "South Africa", 710, false, false, "ZAF", "ZA" },
                    { 208, true, true, 100, false, "South Georgia and the South Sandwich Islands", 239, false, false, "SGS", "GS" },
                    { 209, true, true, 100, false, "South Sudan", 728, false, false, "SSD", "SS" },
                    { 210, true, true, 100, false, "Spain", 724, false, true, "ESP", "ES" },
                    { 211, true, true, 100, false, "Sri Lanka", 144, false, false, "LKA", "LK" },
                    { 212, true, true, 100, false, "Sudan", 729, false, false, "SDN", "SD" },
                    { 213, true, true, 100, false, "Suriname", 740, false, false, "SUR", "SR" },
                    { 214, true, true, 100, false, "Svalbard and Jan Mayen", 744, false, false, "SJM", "SJ" },
                    { 215, true, true, 100, false, "Sweden", 752, false, true, "SWE", "SE" },
                    { 216, true, true, 100, false, "Switzerland", 756, false, false, "CHE", "CH" },
                    { 217, true, true, 100, false, "Syrian Arab Republic", 760, false, false, "SYR", "SY" },
                    { 218, true, true, 100, false, "Taiwan, Province of China", 158, false, false, "TWN", "TW" },
                    { 219, true, true, 100, false, "Tajikistan", 762, false, false, "TJK", "TJ" },
                    { 220, true, true, 100, false, "Tanzania, United Republic of", 834, false, false, "TZA", "TZ" },
                    { 221, true, true, 100, false, "Thailand", 764, false, false, "THA", "TH" },
                    { 222, true, true, 100, false, "Timor-Leste", 626, false, false, "TLS", "TL" },
                    { 223, true, true, 100, false, "Togo", 768, false, false, "TGO", "TG" },
                    { 224, true, true, 100, false, "Tokelau", 772, false, false, "TKL", "TK" },
                    { 225, true, true, 100, false, "Tonga", 776, false, false, "TON", "TO" },
                    { 226, true, true, 100, false, "Trinidad and Tobago", 780, false, false, "TTO", "TT" },
                    { 227, true, true, 100, false, "Tunisia", 788, false, false, "TUN", "TN" },
                    { 228, true, true, 100, false, "Turkey", 792, false, false, "TUR", "TR" },
                    { 229, true, true, 100, false, "Turkmenistan", 795, false, false, "TKM", "TM" },
                    { 230, true, true, 100, false, "Turks and Caicos Islands", 796, false, false, "TCA", "TC" },
                    { 231, true, true, 100, false, "Tuvalu", 798, false, false, "TUV", "TV" },
                    { 232, true, true, 100, false, "Uganda", 800, false, false, "UGA", "UG" },
                    { 233, true, true, 100, false, "Ukraine", 804, false, false, "UKR", "UA" },
                    { 234, true, true, 100, false, "United Arab Emirates", 784, false, false, "ARE", "AE" },
                    { 235, true, true, 100, false, "United Kingdom of Great Britain and Northern Ireland", 826, false, false, "GBR", "GB" },
                    { 236, true, true, 100, false, "United States Minor Outlying Islands", 581, false, false, "UMI", "UM" },
                    { 237, true, true, 1, false, "United States of America", 840, false, false, "USA", "US" },
                    { 238, true, true, 100, false, "Uruguay", 858, false, false, "URY", "UY" },
                    { 239, true, true, 100, false, "Uzbekistan", 860, false, false, "UZB", "UZ" },
                    { 240, true, true, 100, false, "Vanuatu", 548, false, false, "VUT", "VU" },
                    { 241, true, true, 100, false, "Venezuela (Bolivarian Republic of)", 862, false, false, "VEN", "VE" },
                    { 242, true, true, 100, false, "Vietnam", 704, false, false, "VNM", "VN" },
                    { 243, true, true, 100, false, "Virgin Islands (British)", 92, false, false, "VGB", "VG" },
                    { 244, true, true, 100, false, "Virgin Islands (U.S.)", 850, false, false, "VIR", "VI" },
                    { 245, true, true, 100, false, "Wallis and Futuna", 876, false, false, "WLF", "WF" },
                    { 246, true, true, 100, false, "Western Sahara", 732, false, false, "ESH", "EH" },
                    { 247, true, true, 100, false, "Yemen", 887, false, false, "YEM", "YE" },
                    { 248, true, true, 100, false, "Zambia", 894, false, false, "ZMB", "ZM" },
                    { 249, true, true, 100, false, "Zimbabwe", 716, false, false, "ZWE", "ZW" }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "Discount",
                columns: new[] { "id", "admin_comment", "coupon_code", "discount_amount", "discount_limitation_id", "discount_percentage", "discount_type_id", "end_date_utc", "is_active", "limitation_times", "maximum_discount_amount", "maximum_discounted_quantity", "name", "order_total", "requires_coupon_code", "start_date_utc", "use_percentage" },
                values: new object[,]
                {
                    { 1, "AdminComment", "CoponCode1", 0m, 0, 4m, 4, null, true, 1, null, null, "Discount 1", null, true, null, true },
                    { 2, "AdminComment", "CoponCode2", 0m, 15, 6m, 4, null, true, 1, null, null, "Discount 2", null, true, null, true }
                });

            migrationBuilder.InsertData(
                schema: "Cms",
                table: "LinkSection",
                columns: new[] { "id", "is_visible", "key", "title" },
                values: new object[,]
                {
                    { 1, true, "shop", "Shop" },
                    { 2, true, "support", "Support" },
                    { 3, true, "company", "Company" },
                    { 4, true, "promobar", "Promo Bar" },
                    { 5, true, "dealticker", "Deal Ticker" }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "Manufacturer",
                columns: new[] { "id", "created_on_utc", "deleted", "description", "display_order", "image_preview_id", "meta_description", "meta_keywords", "meta_title", "name", "published", "updated_on_utc" },
                values: new object[,]
                {
                    { 3, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "Samsung Electronics", 3, null, "Samsung electronics", "samsung, electronics", "Samsung", "Samsung", true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 4, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "Apple Inc.", 4, null, "Apple products", "apple, iphone, mac", "Apple", "Apple", true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 5, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "LG Electronics", 5, null, "LG Electronics", "lg, electronics", "LG", "LG", true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 6, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "Sony Corporation", 6, null, "Sony electronics", "sony, audio, tv", "Sony", "Sony", true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 7, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "Bosch Home Appliances", 7, null, "Bosch home appliances", "bosch, appliances", "Bosch", "Bosch", true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) },
                    { 8, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, "IKEA", 8, null, "IKEA furniture", "ikea, furniture", "Ikea", "Ikea", true, new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) }
                });

            migrationBuilder.InsertData(
                schema: "Cms",
                table: "Menu",
                columns: new[] { "id", "color", "order", "parent_id", "preview_image_id", "title", "url", "user_id" },
                values: new object[,]
                {
                    { 1, null, 1, null, null, "Home", "/", null },
                    { 2, null, 2, null, null, "Shop", "/Products", null },
                    { 3, null, 3, null, null, "Discover", "/products", null },
                    { 4, null, 4, null, null, "Deals", "/products/?sort=price-asc", null }
                });

            migrationBuilder.InsertData(
                schema: "Auth",
                table: "Permission",
                columns: new[] { "id", "name", "normalized_name" },
                values: new object[,]
                {
                    { 1, "AUTH.USER_MANAGEMENT", "AUTH.USER_MANAGEMENT" },
                    { 2, "AUTH.PERMISSION_MANAGEMENT", "AUTH.PERMISSION_MANAGEMENT" },
                    { 2001, "CMS.SETTINGS_MANAGEMENT", "CMS.SETTINGS_MANAGEMENT" },
                    { 2002, "CMS.ARTICLE_MANAGEMENT", "CMS.ARTICLE_MANAGEMENT" },
                    { 2003, "CMS.TOPIC_MANAGEMENT", "CMS.TOPIC_MANAGEMENT" },
                    { 2004, "CMS.TAG_MANAGEMENT", "CMS.TAG_MANAGEMENT" },
                    { 2005, "CMS.LINK_MANAGEMENT", "CMS.LINK_MANAGEMENT" },
                    { 2006, "CMS.PAGE_MANAGEMENT", "CMS.PAGE_MANAGEMENT" },
                    { 2007, "CMS.MENU_MANAGEMENT", "CMS.MENU_MANAGEMENT" },
                    { 2008, "CMS.SLIDESHOW_MANAGEMENT", "CMS.SLIDESHOW_MANAGEMENT" },
                    { 3001, "CRM.SETTING_MANAGMENT", "CRM.SETTING_MANAGMENT" },
                    { 3002, "CRM.ALL_MESSAGE_MANAGMENT", "CRM.ALL_MESSAGE_MANAGMENT" },
                    { 3003, "CRM.MESSAGE_MANAGMENT", "CRM.MESSAGE_MANAGMENT" },
                    { 3004, "CRM.ALL_EMAIL_INBOX_MANAGMENT", "CRM.ALL_EMAIL_INBOX_MANAGMENT" },
                    { 3005, "CRM.EMAIL_INBOX_MANAGMENT", "CRM.EMAIL_INBOX_MANAGMENT" },
                    { 3006, "CRM.ALL_EMAIL_OUTBOX_MANAGMENT", "CRM.ALL_EMAIL_OUTBOX_MANAGMENT" },
                    { 3007, "CRM.EMAIL_OUTBOX_MANAGMENT", "CRM.EMAIL_OUTBOX_MANAGMENT" },
                    { 3008, "CRM.SUBSCRIBE_MANAGMENT", "CRM.SUBSCRIBE_MANAGMENT" },
                    { 4001, "FS.GALLEY_VIEW", "FS.GALLEY_VIEW" },
                    { 4002, "FS.FILE_UPLOAD", "FS.FILE_UPLOAD" },
                    { 5001, "SALE.CATEGORY_MANAGEMENT", "SALE.CATEGORY_MANAGEMENT" },
                    { 5002, "SALE.PRODUCT_ATTRIBUTE_MANAGEMENT", "SALE.PRODUCT_ATTRIBUTE_MANAGEMENT" },
                    { 5003, "SALE.ORDER_MANAGEMENT", "SALE.ORDER_MANAGEMENT" },
                    { 5004, "SALE.ORDER_DISCOUNT_MANAGEMENT", "SALE.ORDER_DISCOUNT_MANAGEMENT" },
                    { 5007, "SALE.PAYMENT_MANAGEMENT", "SALE.PAYMENT_MANAGEMENT" },
                    { 5008, "SALE.PRODUCT_MANAGEMENT", "SALE.PRODUCT_MANAGEMENT" },
                    { 5009, "SALE.PRODUCT_INVENTORY_MANAGEMENT", "SALE.PRODUCT_INVENTORY_MANAGEMENT" },
                    { 5010, "SALE.PRODUCT_REVIEW_MANAGEMENT", "SALE.PRODUCT_REVIEW_MANAGEMENT" },
                    { 5011, "SALE.PRODUCT_REVIEW_HELPFULNESS_MANAGEMENT", "SALE.PRODUCT_REVIEW_HELPFULNESS_MANAGEMENT" },
                    { 5012, "SALE.PRODUCT_TAG_MANAGEMENT", "SALE.PRODUCT_TAG_MANAGEMENT" },
                    { 5013, "SALE.SEARCH_TERM_MANAGEMENT", "SALE.SEARCH_TERM_MANAGEMENT" },
                    { 5014, "SALE.SHIPMENT_MANAGEMENT", "SALE.SHIPMENT_MANAGEMENT" },
                    { 5015, "SALE.SHOPPING_CART_MANAGEMENT", "SALE.SHOPPING_CART_MANAGEMENT" },
                    { 5016, "SALE.BASE_INFORMATION_MANAGEMENT", "SALE.BASE_INFORMATION_MANAGEMENT" },
                    { 5017, "SALE.DELIVERY_MANAGEMENT", "SALE.DELIVERY_MANAGEMENT" },
                    { 5018, "SALE.DISCOUNT_MANAGEMENT", "SALE.DISCOUNT_MANAGEMENT" },
                    { 5019, "SALE.MANUFACTURER_MANAGEMENT", "SALE.MANUFACTURER_MANAGEMENT" },
                    { 5020, "SALE.COUNTRY_MANAGEMENT", "SALE.COUNTRY_MANAGEMENT" },
                    { 5021, "SALE.STATE_PROVINCE_MANAGEMENT", "SALE.STATE_PROVINCE_MANAGEMENT" },
                    { 5022, "SALE.ADDRESS_MANAGEMENT", "SALE.ADDRESS_MANAGEMENT" },
                    { 5023, "SALE.TAX_MANAGEMENT", "SALE.TAX_MANAGEMENT" },
                    { 5024, "SALE.BUNDLE_MANAGEMENT", "SALE.BUNDLE_MANAGEMENT" },
                    { 6001, "SOCIALS.INSTAGRAM_CONNECTION", "SOCIALS.INSTAGRAM_CONNECTION" },
                    { 6002, "SOCIALS.INSTAGRAM_INBOX", "SOCIALS.INSTAGRAM_INBOX" },
                    { 6003, "SOCIALS.INSTAGRAM_PUBLISH", "SOCIALS.INSTAGRAM_PUBLISH" },
                    { 6004, "SOCIALS.INSTAGRAM_COMMENTS", "SOCIALS.INSTAGRAM_COMMENTS" },
                    { 6005, "SOCIALS.INSTAGRAM_INSIGHTS", "SOCIALS.INSTAGRAM_INSIGHTS" },
                    { 7001, "SETTING.DATABASE_BACKUP_MANAGEMENT", "SETTING.DATABASE_BACKUP_MANAGEMENT" },
                    { 7002, "SETTING.LOGS_MANAGEMENT", "SETTING.LOGS_MANAGEMENT" }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "ProductAttribute",
                columns: new[] { "id", "attribute_type", "description", "display_name", "display_order", "image_preview_id", "key" },
                values: new object[,]
                {
                    { 1, 0, null, "قرمز", 1, null, "red" },
                    { 2, 0, null, "آبی", 2, null, "blue" },
                    { 3, 0, null, "مشکی", 3, null, "black" },
                    { 4, 0, null, "سفید", 4, null, "white" },
                    { 5, 0, null, "سرمه ای", 5, null, "navy" },
                    { 6, 0, null, "خاکستری", 6, null, "gray" },
                    { 7, 0, null, "بژ", 7, null, "beige" },
                    { 8, 0, null, "صورتی", 8, null, "pink" },
                    { 9, 0, null, "زرد", 9, null, "yellow" },
                    { 10, 0, null, "سبز", 10, null, "green" },
                    { 11, 1, null, "XS", 11, null, "xs" },
                    { 12, 1, null, "S", 12, null, "s" },
                    { 13, 1, null, "M", 13, null, "m" },
                    { 14, 1, null, "L", 14, null, "l" },
                    { 15, 1, null, "XL", 15, null, "xl" },
                    { 16, 1, null, "2XL", 16, null, "2xl" },
                    { 17, 1, null, "3XL", 17, null, "3xl" },
                    { 18, 7, null, "غیررسمی", 18, null, "casual" },
                    { 19, 7, null, "رسمی", 19, null, "formal" },
                    { 20, 7, null, "ورزشی", 20, null, "sporty" },
                    { 21, 7, null, "وینتیج", 21, null, "vintage" },
                    { 22, 7, null, "بوهمی", 22, null, "bohemian" },
                    { 23, 6, null, "پنبه", 23, null, "cotton" },
                    { 24, 6, null, "جین", 24, null, "denim" },
                    { 25, 6, null, "چرم", 25, null, "leather" },
                    { 26, 6, null, "ابریشم", 26, null, "silk" },
                    { 27, 6, null, "پشم", 27, null, "wool" },
                    { 28, 6, null, "پلی استر", 28, null, "polyester" },
                    { 29, 6, null, "کتان", 29, null, "linen" },
                    { 30, 12, null, "روزمره", 30, null, "occasion-casual" },
                    { 31, 12, null, "رسمی", 31, null, "occasion-formal" },
                    { 32, 12, null, "مهمانی", 32, null, "occasion-party" },
                    { 33, 12, null, "اداری", 33, null, "occasion-work" },
                    { 34, 13, null, "مردان", 34, null, "gender-men" },
                    { 35, 13, null, "زنان", 35, null, "gender-women" },
                    { 36, 13, null, "همه پسرانه", 36, null, "gender-unisex" }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "ProductTag",
                columns: new[] { "id", "key", "name" },
                values: new object[,]
                {
                    { 1, "bestseller", "Bestseller" },
                    { 2, "popular", "Popular" },
                    { 3, "sale", "Sale" },
                    { 4, "sustainable", "Sustainable" },
                    { 5, "trending", "Trending" },
                    { 6, "Featured", "Featured" }
                });

            migrationBuilder.InsertData(
                schema: "Auth",
                table: "Role",
                columns: new[] { "id", "concurrency_stamp", "name", "normalized_name" },
                values: new object[,]
                {
                    { 1, null, "SUPERADMIN", "SUPERADMIN" },
                    { 2, null, "ADMIN", "ADMIN" },
                    { 3, null, "USER", "USER" },
                    { 4, null, "SUPERVISER", "SUPERVISER" },
                    { 5, null, "GUEST", "GUEST" }
                });

            migrationBuilder.InsertData(
                schema: "Crm",
                table: "SubscribeLabel",
                columns: new[] { "id", "insert_date", "title" },
                values: new object[] { 1, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "General" });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "TaxCategory",
                columns: new[] { "id", "display_order", "name" },
                values: new object[,]
                {
                    { 1, 1, "0% Tax" },
                    { 2, 2, "2% Tax" },
                    { 5, 3, "5% Tax" },
                    { 9, 4, "9% Tax" },
                    { 20, 5, "20% Tax" }
                });

            migrationBuilder.InsertData(
                schema: "Cms",
                table: "Topic",
                columns: new[] { "id", "parent_id", "register_date", "title", "user_id" },
                values: new object[,]
                {
                    { 1, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "General", 1 },
                    { 2, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Announcements", 1 },
                    { 3, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Guides", 1 },
                    { 4, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "How To", 1 },
                    { 5, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "News", 1 },
                    { 6, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Product", 1 }
                });

            migrationBuilder.InsertData(
                schema: "infra",
                table: "language",
                columns: new[] { "id", "culture_info", "is_visible", "name" },
                values: new object[,]
                {
                    { 1, "ar", true, "Arabic" },
                    { 2, "fa-IR", true, "Persian" },
                    { 3, "en-US", true, "English" }
                });

            migrationBuilder.InsertData(
                schema: "Cms",
                table: "Link",
                columns: new[] { "id", "description", "image_preview_id", "link_section_id", "order", "title", "url", "user_id" },
                values: new object[,]
                {
                    { 11, "Browse all products", null, 1, 1, "All Products", "/products", null },
                    { 12, "New Products", null, 1, 2, "New Arrivals", "/products?sort=newest", null },
                    { 13, "Products with most sell", null, 1, 3, "Best Sellers", "/products?sort=popular", null },
                    { 14, "Recommended Products", null, 1, 4, "Deals & Offers", "/products?sort=price-asc", null },
                    { 15, "Gift Cards", null, 1, 5, "Gift Cards", "/products", null },
                    { 21, "Help Center", null, 2, 1, "Help Center", "/pages/help", null },
                    { 22, "Shipping Info", null, 2, 2, "Shipping Info", "/pages/shipping-info", null },
                    { 23, "Returns Rules", null, 2, 3, "Returns", "/pages/returns", null },
                    { 24, "Order Tracking", null, 2, 4, "Order Tracking", "/profile", null },
                    { 25, "Contact Us", null, 2, 5, "Contact Us", "/contact-us", null },
                    { 31, "About Us", null, 3, 1, "About Us", "/pages/about-us", null },
                    { 32, "About", null, 3, 2, "Careers", "/pages/careers", null },
                    { 33, "About", null, 3, 3, "Press", "/pages/press", null },
                    { 34, "Privacy Policy", null, 3, 4, "Privacy Policy", "/pages/privacy-policy", null },
                    { 35, "Terms of Service", null, 3, 5, "Terms of Service", "/pages/terms-service", null },
                    { 40, null, null, 4, 5, "✨ New Arrivals Just Dropped!", "#", null },
                    { 41, null, null, 4, 5, "🔥 Summer Sale — Up to 60% OFF!", "#", null },
                    { 42, null, null, 4, 5, "🎁 Use code WELCOME15 — 15% off!", "#", null },
                    { 43, null, null, 4, 5, "🎁 Use code WELCOME15 for 15% off your first order", "#", null },
                    { 51, null, null, 5, 5, "🔥 Flash Sale: Up to 60% OFF Electronics", "#", null },
                    { 52, null, null, 5, 5, "🚚 Free Shipping on Orders Over $50", "#", null },
                    { 53, null, null, 5, 5, "🎁 Use Code WELCOME15 for 15% Off", "#", null },
                    { 54, null, null, 5, 5, "⚡ New Arrivals Just Dropped — Shop Now", "#", null },
                    { 55, null, null, 5, 5, "💎 Premium Collection — Exclusive Deals", "#", null },
                    { 56, null, null, 5, 5, "🔄 Easy 30-Day Returns on All Orders", "#", null },
                    { 57, null, null, 5, 5, "⭐ 50K+ Happy Customers Worldwide", "#", null },
                    { 58, null, null, 5, 5, "🔒 100% Secure Checkout — SSL Encrypted", "#", null }
                });

            migrationBuilder.InsertData(
                schema: "Cms",
                table: "Menu",
                columns: new[] { "id", "color", "order", "parent_id", "preview_image_id", "title", "url", "user_id" },
                values: new object[,]
                {
                    { 22, "#6A5ACD", 2, 2, null, "Electronics", "/products/?categories=electronics", null },
                    { 23, "#E63946", 3, 2, null, "Fashion", "/products/?categories=fashion", null },
                    { 24, "#20B2AA", 3, 2, null, "Home & Living", "/products/?categories=home-living", null },
                    { 25, "#FFC107", 3, 2, null, "Sports", "/products/?categories=sports", null },
                    { 26, "#FF69B4", 3, 2, null, "Beauty", "/products/?categories=beauty", null },
                    { 27, "#10B981", 3, 2, null, "Books", "/products/?categories=books", null }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "Product",
                columns: new[] { "id", "admin_comment", "allow_customer_reviews", "allowed_quantities", "approved_rating_sum", "approved_total_reviews", "available_end_date_time_utc", "available_for_pre_order", "available_start_date_time_utc", "call_for_price", "create_user_id", "created_on_utc", "currency_type", "deleted", "delivery_date_type", "disable_buy_button", "disable_wishlist_button", "display_order", "display_stock_quantity", "full_description", "has_discounts_applied", "image_preview_id", "is_free_shipping", "is_tax_exempt", "mark_as_new", "mark_as_new_end_date_time_utc", "mark_as_new_start_date_time_utc", "measure_type", "meta_description", "meta_keywords", "meta_title", "min_stock_quantity", "name", "not_returnable", "notify_admin_for_quantity_below", "order_maximum_quantity", "order_minimum_quantity", "published", "sku", "short_description", "show_on_homepage", "slug", "tax_category_id", "update_user_id", "updated_on_utc" },
                values: new object[,]
                {
                    { 1000, null, true, false, 0, 0, null, false, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), 2, false, 2, false, false, 1, false, "کت جین با کیفیت بالا با برش کلاسیک. عالی برای لایه بندی.", false, null, false, false, false, null, null, 2, "کت جین آبی کلاسیک", "جین, کت, غیررسمی", "کت جین کلاسیک", 0, "کت جین کلاسیک", false, false, 1000, 1, true, "CLOTH-1000", "کت جین آبی کلاسیک", true, "denim-jacket", 1, null, null },
                    { 1001, null, true, false, 0, 0, null, false, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), 2, false, 2, false, false, 2, false, "لباس تابستانی با دامن پاف دار و طرح گل زیبا.", false, null, false, false, true, null, null, 2, "لباس تابستانی گلدار", "لباس, تابستانه, گلدار", "لباس تابستانی گلدار", 0, "لباس تابستانی گلدار", false, false, 1000, 1, true, "CLOTH-1001", "لباس تابستانی سبک با طرح گل", true, "summer-floral-dress", 1, null, null },
                    { 1002, null, true, false, 0, 0, null, false, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), 2, false, 2, false, false, 3, false, "تیشرت نخی نرم و راحت", false, null, false, false, false, null, null, 2, "تیشرت غیررسمی", "تیشرت, غیررسمی, تابستانه", "تیشرت غیررسمی", 0, "تیشرت غیررسمی", false, false, 1000, 1, true, "CLOTH-1002", "تیشرت راحتی", true, "casual-shirt", 1, null, null },
                    { 1003, null, true, false, 0, 0, null, false, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), false, null, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), 2, false, 2, false, false, 4, false, "شلوار جین مردانه با برش تنگ", false, null, false, false, true, null, null, 2, "شلوار جین زنانه", "شلوار, جین, زنانه", "شلوار جین زنانه", 0, "شلوار جین زنانه", false, false, 1000, 1, true, "CLOTH-1003", "شلوار جین باکیفیت", true, "women-s-jeans", 1, null, null }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "StateProvince",
                columns: new[] { "id", "abbreviation", "country_id", "display_order", "name", "published" },
                values: new object[,]
                {
                    { 1, "", 12, 0, "Երևան", false },
                    { 2, "", 12, 1, "Արարատի մարզ", false },
                    { 3, "", 12, 2, "Արմավիրի մարզ", false },
                    { 4, "", 12, 3, "Կոտայքի մարզ", false },
                    { 5, "", 12, 4, "Արագածոտնի մարտ", false },
                    { 6, "", 12, 5, "Գեղարքունիքի մարզ", false },
                    { 7, "", 12, 6, "Շիրակի մարզ", false },
                    { 8, "", 12, 7, "Լոռու մարզ", false },
                    { 9, "", 12, 8, "Վայոց ձորի մարզ", false },
                    { 10, "", 12, 9, "Սյունիքի մարզ", false },
                    { 11, "", 12, 10, "Տավուշի մարզ", false },
                    { 12, "CABA", 11, 1, "Ciudad Autonoma de Buenos Aires", false },
                    { 13, "BA", 11, 2, "Buenos Aires", false },
                    { 14, "CA", 11, 3, "Catamarca", false },
                    { 15, "CH", 11, 3, "Chaco", false },
                    { 16, "CT", 11, 3, "Chubut", false },
                    { 17, "CB", 11, 3, "Cordoba", false },
                    { 18, "CR", 11, 3, "Corrientes", false },
                    { 19, "ER", 11, 3, "Entre Rios", false },
                    { 20, "FO", 11, 3, "Formosa", false },
                    { 21, "JY", 11, 3, "Jujuy", false },
                    { 22, "LP", 11, 3, "La Pampa", false },
                    { 23, "LR", 11, 3, "La Rioja", false },
                    { 24, "MZ", 11, 3, "Mendoza", false },
                    { 25, "MI", 11, 3, "Misiones", false },
                    { 26, "NQ", 11, 3, "Neuquen", false },
                    { 27, "RN", 11, 3, "Rio Negro", false },
                    { 28, "SA", 11, 3, "Salta", false },
                    { 29, "SJ", 11, 3, "San Juan", false },
                    { 30, "SL", 11, 3, "San Luis", false },
                    { 31, "SC", 11, 3, "Santa Cruz", false },
                    { 32, "SF", 11, 3, "Santa Fe", false },
                    { 33, "SE", 11, 3, "Santiago del Estero", false },
                    { 34, "TF", 11, 3, "Tierra del Fuego", false },
                    { 35, "TU", 11, 3, "Tucuman", false },
                    { 36, "W", 15, 1, "Wien", false },
                    { 37, "NÖ", 15, 2, "Niederösterreich", false },
                    { 38, "OÖ", 15, 3, "Oberösterreich", false },
                    { 39, "S", 15, 4, "Salzburg", false },
                    { 40, "T", 15, 5, "Tirol", false },
                    { 41, "V", 15, 6, "Vorarlberg", false },
                    { 42, "B", 15, 7, "Burgenland", false },
                    { 43, "ST", 15, 8, "Steiermark", false },
                    { 44, "K", 15, 9, "Kärnten", false },
                    { 45, "", 14, 0, "Australian Capital Territory", false },
                    { 46, "", 14, 0, "New South Wales", false },
                    { 47, "", 14, 0, "Northern Territory", false },
                    { 48, "", 14, 0, "Queensland", false },
                    { 49, "", 14, 0, "South Australia", false },
                    { 50, "", 14, 0, "Tasmania", false },
                    { 51, "", 14, 0, "Victoria", false },
                    { 52, "", 14, 0, "Western Australia", false },
                    { 53, "", 19, 2, "বরগুনা", false },
                    { 54, "", 19, 2, "বরিশাল", false },
                    { 55, "", 19, 2, "ভোলা", false },
                    { 56, "", 19, 2, "ঝালকাঠি", false },
                    { 57, "", 19, 2, "পটুয়াখালী", false },
                    { 58, "", 19, 2, "পিরোজপুর", false },
                    { 59, "", 19, 2, "বান্দরবান", false },
                    { 60, "", 19, 2, "ব্রাহ্মণবাড়ীয়া", false },
                    { 61, "", 19, 2, "চাঁদপুর", false },
                    { 62, "", 19, 2, "চট্টগ্রাম", false },
                    { 63, "", 19, 2, "কুমিল্লা", false },
                    { 64, "", 19, 2, "কক্সবাজার", false },
                    { 65, "", 19, 2, "ফেনী", false },
                    { 66, "", 19, 2, "খাগড়াছড়ি", false },
                    { 67, "", 19, 2, "লক্ষ্মীপুর", false },
                    { 68, "", 19, 2, "নোয়াখালী", false },
                    { 69, "", 19, 2, "রাঙ্গামাটি", false },
                    { 70, "", 19, 1, "ঢাকা", false },
                    { 71, "", 19, 2, "ফরিদপুর", false },
                    { 72, "", 19, 2, "গাজীপুর", false },
                    { 73, "", 19, 2, "গোপালগঞ্জ", false },
                    { 74, "", 19, 2, "কিশোরগঞ্জ", false },
                    { 75, "", 19, 2, "মাদারীপুর", false },
                    { 76, "", 19, 2, "মানিকগঞ্জ", false },
                    { 77, "", 19, 2, "মুন্সীগঞ্জ", false },
                    { 78, "", 19, 2, "নারায়ণগঞ্জ", false },
                    { 79, "", 19, 2, "নরসিংদী", false },
                    { 80, "", 19, 2, "রাজবাড়ী", false },
                    { 81, "", 19, 2, "শরীয়তপুর", false },
                    { 82, "", 19, 2, "টাঙ্গাইল", false },
                    { 83, "", 19, 2, "বাগেরহাট", false },
                    { 84, "", 19, 2, "চুয়াডাঙ্গা", false },
                    { 85, "", 19, 2, "যশোর", false },
                    { 86, "", 19, 2, "ঝিনাইদহ", false },
                    { 87, "", 19, 2, "খুলনা", false },
                    { 88, "", 19, 2, "কুষ্টিয়া", false },
                    { 89, "", 19, 2, "মাগুরা", false },
                    { 90, "", 19, 2, "মেহেরপুর", false },
                    { 91, "", 19, 2, "নড়াইল", false },
                    { 92, "", 19, 2, "সাতক্ষিরা", false },
                    { 93, "", 19, 2, "জামালপুর", false },
                    { 94, "", 19, 2, "ময়মনসিংহ", false },
                    { 95, "", 19, 2, "নেত্রকোনা", false },
                    { 96, "", 19, 2, "শেরপুর", false },
                    { 97, "", 19, 2, "বগুড়া", false },
                    { 98, "", 19, 2, "জয়পুরহাট", false },
                    { 99, "", 19, 2, "নওগাঁ", false },
                    { 100, "", 19, 2, "নাটোর", false },
                    { 101, "", 19, 2, "চাঁপাই নবাবগঞ্জ", false },
                    { 102, "", 19, 2, "পাবনা", false },
                    { 103, "", 19, 2, "রাজশাহী", false },
                    { 104, "", 19, 2, "সিরাজগঞ্জ", false },
                    { 105, "", 19, 2, "দিনাজপুর", false },
                    { 106, "", 19, 2, "গাইবান্ধা", false },
                    { 107, "", 19, 2, "কুড়িগ্রাম", false },
                    { 108, "", 19, 2, "লালমনিরহাট", false },
                    { 109, "", 19, 2, "নীলফামারী", false },
                    { 110, "", 19, 2, "পঞ্চগড়", false },
                    { 111, "", 19, 2, "রংপুর", false },
                    { 112, "", 19, 2, "ঠাকুরগাঁও", false },
                    { 113, "", 19, 2, "হবিগঞ্জ", false },
                    { 114, "", 19, 2, "মৌলভীবাজার", false },
                    { 115, "", 19, 2, "সুনামগঞ্জ", false },
                    { 116, "", 19, 2, "সিলেট", false },
                    { 117, "ANT", 22, 0, "Antwerpen", false },
                    { 118, "VBR", 22, 0, "Brabant wallon", false },
                    { 119, "HAI", 22, 0, "Hainaut", false },
                    { 120, "LIE", 22, 0, "Liège", false },
                    { 121, "LIM", 22, 0, "Limburg", false },
                    { 122, "LUX", 22, 0, "Luxembourg", false },
                    { 123, "NAM", 22, 0, "Namur", false },
                    { 124, "OVL", 22, 0, "Oost-Vlaanderen", false },
                    { 125, "VBR", 22, 0, "Vlaams-Brabant", false },
                    { 126, "WVL", 22, 0, "West-Vlaanderen", false },
                    { 127, "", 35, 0, "Blagoevgrad", false },
                    { 128, "", 35, 0, "Burgas", false },
                    { 129, "", 35, 0, "Dobrich", false },
                    { 130, "", 35, 0, "Gabrovo", false },
                    { 131, "", 35, 0, "Haskovo", false },
                    { 132, "", 35, 0, "Kardzhali", false },
                    { 133, "", 35, 0, "Kyustendil", false },
                    { 134, "", 35, 0, "Lovech", false },
                    { 135, "", 35, 0, "Montana", false },
                    { 136, "", 35, 0, "Pazardzhik", false },
                    { 137, "", 35, 0, "Pernik", false },
                    { 138, "", 35, 0, "Pleven", false },
                    { 139, "", 35, 0, "Plovdiv", false },
                    { 140, "", 35, 0, "Razgrad", false },
                    { 141, "", 35, 0, "Ruse", false },
                    { 142, "", 35, 0, "Shumen", false },
                    { 143, "", 35, 0, "Silistra", false },
                    { 144, "", 35, 0, "Sliven", false },
                    { 145, "", 35, 0, "Smolyan", false },
                    { 146, "", 35, 0, "Sofia", false },
                    { 147, "", 35, 0, "Sofia city", false },
                    { 148, "", 35, 0, "Stara Zagora", false },
                    { 149, "", 35, 0, "Targovishte", false },
                    { 150, "", 35, 0, "Varna", false },
                    { 151, "", 35, 0, "Veliko Tarnovo", false },
                    { 152, "", 35, 0, "Vidin", false },
                    { 153, "", 35, 0, "Vratsa", false },
                    { 154, "", 35, 0, "Yambol", false },
                    { 155, "", 34, 1, "Belait", false },
                    { 156, "", 34, 2, "Brunei-Muara", false },
                    { 157, "", 34, 3, "Temburong", false },
                    { 158, "", 34, 4, "Tutong", false },
                    { 159, "AC", 32, 0, "Acre", false },
                    { 160, "AL", 32, 0, "Alagoas", false },
                    { 161, "AP", 32, 0, "Amapá", false },
                    { 162, "AM", 32, 0, "Amazonas", false },
                    { 163, "BA", 32, 0, "Bahia", false },
                    { 164, "CE", 32, 0, "Ceará", false },
                    { 165, "DF", 32, 0, "Distrito Federal", false },
                    { 166, "ES", 32, 0, "Espírito Santo", false },
                    { 167, "GO", 32, 0, "Goiás", false },
                    { 168, "MA", 32, 0, "Maranhão", false },
                    { 169, "MT", 32, 0, "Mato Grosso", false },
                    { 170, "MS", 32, 0, "Mato Grosso do Sul", false },
                    { 171, "MG", 32, 0, "Minas Gerais", false },
                    { 172, "PA", 32, 0, "Pará", false },
                    { 173, "PB", 32, 0, "Paraíba", false },
                    { 174, "PR", 32, 0, "Paraná", false },
                    { 175, "PE", 32, 0, "Pernambuco", false },
                    { 176, "PI", 32, 0, "Piauí", false },
                    { 177, "RJ", 32, 0, "Rio de Janeiro", false },
                    { 178, "RN", 32, 0, "Rio Grande do Norte", false },
                    { 179, "RS", 32, 0, "Rio Grande do Sul", false },
                    { 180, "RO", 32, 0, "Rondônia", false },
                    { 181, "RR", 32, 0, "Roraima", false },
                    { 182, "SC", 32, 0, "Santa Catarina", false },
                    { 183, "SP", 32, 0, "São Paulo", false },
                    { 184, "SE", 32, 0, "Sergipe", false },
                    { 185, "TO", 32, 0, "Tocantins", false },
                    { 186, "1", 21, 1, "Брестская область", false },
                    { 187, "2", 21, 1, "Витебская область", false },
                    { 188, "3", 21, 1, "Гомельская область", false },
                    { 189, "4", 21, 1, "Гродненская область", false },
                    { 190, "5", 21, 1, "Минская область", false },
                    { 191, "6", 21, 1, "Могилёвская область", false },
                    { 192, "7", 21, 1, "Минск", false },
                    { 193, "AB", 41, 1, "Alberta", false },
                    { 194, "BC", 41, 1, "British Columbia", false },
                    { 195, "MB", 41, 1, "Manitoba", false },
                    { 196, "NB", 41, 1, "New Brunswick", false },
                    { 197, "NL", 41, 1, "Newfoundland and Labrador", false },
                    { 198, "NT", 41, 1, "Northwest Territories", false },
                    { 199, "NS", 41, 1, "Nova Scotia", false },
                    { 200, "NU", 41, 1, "Nunavut", false },
                    { 201, "ON", 41, 1, "Ontario", false },
                    { 202, "PE", 41, 1, "Prince Edward Island", false },
                    { 203, "QC", 41, 1, "Quebec", false },
                    { 204, "SK", 41, 1, "Saskatchewan", false },
                    { 205, "YU", 41, 1, "Yukon Territory", false },
                    { 206, "AG", 216, 0, "Aargau", false },
                    { 207, "AR", 216, 0, "Appenzell Ausserrhoden", false },
                    { 208, "AI", 216, 0, "Appenzell Innerrhoden", false },
                    { 209, "BL", 216, 0, "Basel-Landschaft", false },
                    { 210, "BS", 216, 0, "Basel-Stadt", false },
                    { 211, "BE", 216, 0, "Bern", false },
                    { 212, "FR", 216, 0, "Fribourg/Freiburg", false },
                    { 213, "GE", 216, 0, "Genève", false },
                    { 214, "GL", 216, 0, "Glarus", false },
                    { 215, "GR", 216, 0, "Graubünden/Grischun", false },
                    { 216, "JU", 216, 0, "Jura", false },
                    { 217, "LU", 216, 0, "Luzern", false },
                    { 218, "NE", 216, 0, "Neuchâtel", false },
                    { 219, "NW", 216, 0, "Nidwalden", false },
                    { 220, "OW", 216, 0, "Obwalden", false },
                    { 221, "SH", 216, 0, "Schaffhausen", false },
                    { 222, "SZ", 216, 0, "Schwyz", false },
                    { 223, "SO", 216, 0, "Solothurn", false },
                    { 224, "SG", 216, 0, "St. Gallen", false },
                    { 225, "TI", 216, 0, "Ticino", false },
                    { 226, "TG", 216, 0, "Thurgau", false },
                    { 227, "UR", 216, 0, "Uri", false },
                    { 228, "VD", 216, 0, "Vaud", false },
                    { 229, "VS", 216, 0, "Valais/Wallis", false },
                    { 230, "ZG", 216, 0, "Zug", false },
                    { 231, "ZH", 216, 0, "Zürich", false },
                    { 232, "北京市", 46, 1, "北京市", false },
                    { 233, "天津市", 46, 2, "天津市", false },
                    { 234, "河北省", 46, 3, "河北省", false },
                    { 235, "山西省", 46, 4, "山西省", false },
                    { 236, "内蒙古自治区", 46, 5, "内蒙古自治区", false },
                    { 237, "辽宁省", 46, 6, "辽宁省", false },
                    { 238, "吉林省", 46, 7, "吉林省", false },
                    { 239, "黑龙江省", 46, 8, "黑龙江省", false },
                    { 240, "上海市", 46, 9, "上海市", false },
                    { 241, "江苏省", 46, 10, "江苏省", false },
                    { 242, "浙江省", 46, 11, "浙江省", false },
                    { 243, "安徽省", 46, 12, "安徽省", false },
                    { 244, "福建省", 46, 13, "福建省", false },
                    { 245, "江西省", 46, 14, "江西省", false },
                    { 246, "山东省", 46, 15, "山东省", false },
                    { 247, "河南省", 46, 16, "河南省", false },
                    { 248, "湖北省", 46, 17, "湖北省", false },
                    { 249, "湖南省", 46, 18, "湖南省", false },
                    { 250, "广东省", 46, 19, "广东省", false },
                    { 251, "广西壮族自治区", 46, 20, "广西壮族自治区", false },
                    { 252, "海南省", 46, 21, "海南省", false },
                    { 253, "重庆市", 46, 22, "重庆市", false },
                    { 254, "四川省", 46, 23, "四川省", false },
                    { 255, "贵州省", 46, 24, "贵州省", false },
                    { 256, "云南省", 46, 25, "云南省", false },
                    { 257, "西藏自治区", 46, 26, "西藏自治区", false },
                    { 258, "陕西省", 46, 27, "陕西省", false },
                    { 259, "甘肃省", 46, 28, "甘肃省", false },
                    { 260, "青海省", 46, 29, "青海省", false },
                    { 261, "宁夏回族自治区", 46, 30, "宁夏回族自治区", false },
                    { 262, "新疆维吾尔自治区", 46, 31, "新疆维吾尔自治区", false },
                    { 263, "香港特别行政区", 46, 32, "香港特别行政区", false },
                    { 264, "澳门特别行政区", 46, 33, "澳门特别行政区", false },
                    { 265, "台湾省", 46, 34, "台湾省", false },
                    { 266, "", 49, 0, "Amazonas", false },
                    { 267, "", 49, 0, "Antioquia", false },
                    { 268, "", 49, 0, "Arauca", false },
                    { 269, "", 49, 0, "Atlántico", false },
                    { 270, "", 49, 0, "Bolívar", false },
                    { 271, "", 49, 0, "Boyacá", false },
                    { 272, "", 49, 0, "Caldas", false },
                    { 273, "", 49, 0, "Caquetá", false },
                    { 274, "", 49, 0, "Casanare", false },
                    { 275, "", 49, 0, "Cauca", false },
                    { 276, "", 49, 0, "Cesar", false },
                    { 277, "", 49, 0, "Chocó", false },
                    { 278, "", 49, 0, "Córdoba", false },
                    { 279, "", 49, 0, "Cundinamarca", false },
                    { 280, "", 49, 0, "Guainía", false },
                    { 281, "", 49, 0, "Guaviare", false },
                    { 282, "", 49, 0, "Huila", false },
                    { 283, "", 49, 0, "La Guajira", false },
                    { 284, "", 49, 0, "Magdalena", false },
                    { 285, "", 49, 0, "Meta", false },
                    { 286, "", 49, 0, "Nariño", false },
                    { 287, "", 49, 0, "Norte de Santander", false },
                    { 288, "", 49, 0, "Putumayo", false },
                    { 289, "", 49, 0, "Quindío", false },
                    { 290, "", 49, 0, "Risaralda", false },
                    { 291, "", 49, 0, "San Andrés y Providencia", false },
                    { 292, "", 49, 0, "Santander", false },
                    { 293, "", 49, 0, "Sucre", false },
                    { 294, "", 49, 0, "Tolima", false },
                    { 295, "", 49, 0, "Valle del Cauca", false },
                    { 296, "", 49, 0, "Vaupés", false },
                    { 297, "", 49, 0, "Vichada", false },
                    { 298, "CR-A", 54, 1, "Alajuela", false },
                    { 299, "CR-C", 54, 1, "Cartago", false },
                    { 300, "CR-G", 54, 1, "Guanacaste", false },
                    { 301, "CR-H", 54, 1, "Heredia", false },
                    { 302, "CR-L", 54, 1, "Limón", false },
                    { 303, "CR-P", 54, 1, "Puntarenas", false },
                    { 304, "CR-SJ", 54, 1, "San José", false },
                    { 305, "", 57, 1, "Pinar del Río", false },
                    { 306, "", 57, 2, "Artemisa", false },
                    { 307, "", 57, 3, "La Habana", false },
                    { 308, "", 57, 4, "Mayabeque", false },
                    { 309, "", 57, 5, "Matanzas", false },
                    { 310, "", 57, 6, "Cienfuegos", false },
                    { 311, "", 57, 7, "Villa Clara", false },
                    { 312, "", 57, 8, "Sancti Spíritus", false },
                    { 313, "", 57, 9, "Ciego de Ávila", false },
                    { 314, "", 57, 10, "Camagüey", false },
                    { 315, "", 57, 11, "Las Tunas", false },
                    { 316, "", 57, 12, "Holguín", false },
                    { 317, "", 57, 13, "Granma", false },
                    { 318, "", 57, 14, "Santiago de Cuba", false },
                    { 319, "", 57, 15, "Guantánamo", false },
                    { 320, "", 57, 16, "Isla de la Juventud", false },
                    { 321, "", 59, 0, "Famagusta district", false },
                    { 322, "", 59, 0, "Kyrenia district", false },
                    { 323, "", 59, 0, "Limassol district", false },
                    { 324, "", 59, 0, "Larnaca district", false },
                    { 325, "", 59, 0, "Nicosia district", false },
                    { 326, "", 59, 0, "Paphos district", false },
                    { 327, "", 60, 0, "Hlavní město Praha", false },
                    { 328, "", 60, 0, "Středočeský kraj", false },
                    { 329, "", 60, 0, "Jihočeský kraj", false },
                    { 330, "", 60, 0, "Plzeňský kraj", false },
                    { 331, "", 60, 0, "Karlovarský kraj", false },
                    { 332, "", 60, 0, "Ústecký kraj", false },
                    { 333, "", 60, 0, "Liberecký kraj", false },
                    { 334, "", 60, 0, "Královéhradecký kraj", false },
                    { 335, "", 60, 0, "Pardubický kraj", false },
                    { 336, "", 60, 0, "Kraj Vysočina", false },
                    { 337, "", 60, 0, "Jihomoravský kraj", false },
                    { 338, "", 60, 0, "Olomoucký kraj", false },
                    { 339, "", 60, 0, "Zlínský kraj", false },
                    { 340, "", 60, 0, "Moravskoslezský kraj", false },
                    { 341, "84", 61, 1, "Hovedstaden", false },
                    { 342, "82", 61, 2, "Midtjylland", false },
                    { 343, "81", 61, 3, "Nordjylland", false },
                    { 344, "85", 61, 4, "Sjælland", false },
                    { 345, "83", 61, 5, "Syddanmark", false },
                    { 346, "BW", 84, 0, "Baden-Württemberg", false },
                    { 347, "BY", 84, 0, "Bayern", false },
                    { 348, "BE", 84, 0, "Berlin", false },
                    { 349, "BB", 84, 0, "Brandenburg", false },
                    { 350, "HB", 84, 0, "Bremen", false },
                    { 351, "HH", 84, 0, "Hamburg", false },
                    { 352, "HE", 84, 0, "Hessen", false },
                    { 353, "MV", 84, 0, "Mecklenburg-Vorpommern", false },
                    { 354, "NI", 84, 0, "Niedersachsen", false },
                    { 355, "NW", 84, 0, "Nordrhein-Westfalen", false },
                    { 356, "RP", 84, 0, "Rheinland-Pfalz", false },
                    { 357, "SL", 84, 0, "Saarland", false },
                    { 358, "SN", 84, 0, "Sachsen", false },
                    { 359, "ST", 84, 0, "Sachsen-Anhalt", false },
                    { 360, "SH", 84, 0, "Schleswig-Holstein", false },
                    { 361, "TH", 84, 0, "Thüringen", false },
                    { 362, "37", 70, 1, "Harjumaa", false },
                    { 363, "39", 70, 2, "Hiiumaa", false },
                    { 364, "44", 70, 3, "Ida-Virumaa", false },
                    { 365, "49", 70, 4, "Jõgevamaa", false },
                    { 366, "51", 70, 5, "Järvamaa", false },
                    { 367, "57", 70, 6, "Läänemaa", false },
                    { 368, "59", 70, 7, "Lääne-Virumaa", false },
                    { 369, "65", 70, 8, "Põlvamaa", false },
                    { 370, "67", 70, 9, "Pärnumaa", false },
                    { 371, "70", 70, 10, "Raplamaa", false },
                    { 372, "74", 70, 11, "Saaremaa", false },
                    { 373, "78", 70, 12, "Tartumaa", false },
                    { 374, "82", 70, 13, "Valgamaa", false },
                    { 375, "84", 70, 14, "Viljandimaa", false },
                    { 376, "86", 70, 15, "Võrumaa", false },
                    { 377, "", 66, 1, "Cairo", false },
                    { 378, "", 66, 2, "Alexandria", false },
                    { 379, "", 66, 3, "Ismailia", false },
                    { 380, "", 66, 4, "Aswan", false },
                    { 381, "", 66, 5, "Asyut", false },
                    { 382, "", 66, 6, "Beheira", false },
                    { 383, "", 66, 7, "Beni Suef", false },
                    { 384, "", 66, 8, "Dakahlia", false },
                    { 385, "", 66, 9, "Damietta", false },
                    { 386, "", 66, 10, "Faiyum", false },
                    { 387, "", 66, 11, "Gharbia", false },
                    { 388, "", 66, 12, "Giza", false },
                    { 389, "", 66, 13, "Kafr El Sheikh", false },
                    { 390, "", 66, 14, "Luxor", false },
                    { 391, "", 66, 15, "Matruh", false },
                    { 392, "", 66, 16, "Minya", false },
                    { 393, "", 66, 17, "Monufia", false },
                    { 394, "", 66, 18, "New Valley", false },
                    { 395, "", 66, 19, "North Sinai", false },
                    { 396, "", 66, 20, "Port Said", false },
                    { 397, "", 66, 21, "Qalyubia", false },
                    { 398, "", 66, 22, "Qena", false },
                    { 399, "", 66, 23, "Red Sea", false },
                    { 400, "", 66, 24, "Sharqia", false },
                    { 401, "", 66, 25, "Sohag", false },
                    { 402, "", 66, 26, "South Sinai", false },
                    { 403, "", 66, 27, "Suez", false },
                    { 404, "", 210, 1, "Álava", false },
                    { 405, "", 210, 2, "Albacete", false },
                    { 406, "", 210, 3, "Alicante", false },
                    { 407, "", 210, 4, "Almería", false },
                    { 408, "", 210, 5, "Ávila", false },
                    { 409, "", 210, 6, "Badajoz", false },
                    { 410, "", 210, 7, "Baleares (Illes)", false },
                    { 411, "", 210, 8, "Barcelona", false },
                    { 412, "", 210, 9, "Burgos", false },
                    { 413, "", 210, 10, "Cáceres", false },
                    { 414, "", 210, 11, "Cádiz", false },
                    { 415, "", 210, 12, "Castellón", false },
                    { 416, "", 210, 13, "Ciudad Real", false },
                    { 417, "", 210, 14, "Córdoba", false },
                    { 418, "", 210, 15, "A Coruña", false },
                    { 419, "", 210, 16, "Cuenca", false },
                    { 420, "", 210, 17, "Girona", false },
                    { 421, "", 210, 18, "Granada", false },
                    { 422, "", 210, 19, "Guadalajara", false },
                    { 423, "", 210, 20, "Guipúzcoa", false },
                    { 424, "", 210, 21, "Huelva", false },
                    { 425, "", 210, 22, "Huesca", false },
                    { 426, "", 210, 23, "Jaén", false },
                    { 427, "", 210, 24, "León", false },
                    { 428, "", 210, 25, "Lleida", false },
                    { 429, "", 210, 26, "La Rioja", false },
                    { 430, "", 210, 27, "Lugo", false },
                    { 431, "", 210, 28, "Madrid", false },
                    { 432, "", 210, 29, "Málaga", false },
                    { 433, "", 210, 30, "Murcia", false },
                    { 434, "", 210, 31, "Navarra", false },
                    { 435, "", 210, 32, "Ourense", false },
                    { 436, "", 210, 33, "Asturias", false },
                    { 437, "", 210, 34, "Palencia", false },
                    { 438, "", 210, 35, "Las Palmas", false },
                    { 439, "", 210, 36, "Pontevedra", false },
                    { 440, "", 210, 37, "Salamanca", false },
                    { 441, "", 210, 38, "Santa Cruz de Tenerife", false },
                    { 442, "", 210, 39, "Cantabria", false },
                    { 443, "", 210, 40, "Segovia", false },
                    { 444, "", 210, 41, "Sevilla", false },
                    { 445, "", 210, 42, "Soria", false },
                    { 446, "", 210, 43, "Tarragona", false },
                    { 447, "", 210, 44, "Teruel", false },
                    { 448, "", 210, 45, "Toledo", false },
                    { 449, "", 210, 46, "Valencia", false },
                    { 450, "", 210, 47, "Valladolid", false },
                    { 451, "", 210, 48, "Vizcaya", false },
                    { 452, "", 210, 49, "Zamora", false },
                    { 453, "", 210, 50, "Zaragoza", false },
                    { 454, "", 210, 51, "Ceuta", false },
                    { 455, "", 210, 52, "Melilla", false },
                    { 456, "01", 76, 1, "Ahvenanmaan maakunta/Landskapet Åland", false },
                    { 457, "02", 76, 2, "Etelä-Karjala/Södra Karelen", false },
                    { 458, "03", 76, 3, "Etelä-Pohjanmaa/Södra Österbotten", false },
                    { 459, "04", 76, 4, "Etelä-Savo/Södra Savolax", false },
                    { 460, "05", 76, 5, "Kainuu/Kajanaland", false },
                    { 461, "06", 76, 6, "Kanta-Häme/Egentliga Tavastland", false },
                    { 462, "07", 76, 7, "Keski-Pohjanmaa/Mellersta Österbotten", false },
                    { 463, "08", 76, 8, "Keski-Suomi/Mellersta Finland", false },
                    { 464, "09", 76, 9, "Kymenlaakso/Kymmenedalen", false },
                    { 465, "10", 76, 10, "Lappi/Lappland", false },
                    { 466, "11", 76, 11, "Pirkanmaa/Birkaland", false },
                    { 467, "12", 76, 12, "Pohjanmaa/Österbotten", false },
                    { 468, "13", 76, 13, "Pohjois-Karjala/Norra Karelen", false },
                    { 469, "14", 76, 14, "Pohjois-Pohjanmaa/Norra Österbotten", false },
                    { 470, "15", 76, 15, "Pohjois-Savo/Norra Savolax", false },
                    { 471, "16", 76, 16, "Päijät-Häme/Päijänne-Tavastland", false },
                    { 472, "17", 76, 17, "Satakunta/Satakunda", false },
                    { 473, "18", 76, 18, "Uusimaa/Nyland", false },
                    { 474, "19", 76, 19, "Varsinais-Suomi/Egentliga Finland", false },
                    { 475, "01", 77, 1, "Ain", false },
                    { 476, "02", 77, 2, "Aisne", false },
                    { 477, "03", 77, 3, "Allier", false },
                    { 478, "04", 77, 4, "Alpes de Hautes-Provence", false },
                    { 479, "05", 77, 5, "Alpes (Hautes)", false },
                    { 480, "06", 77, 6, "Alpes Maritimes", false },
                    { 481, "07", 77, 7, "Ardèche", false },
                    { 482, "08", 77, 8, "Ardennes", false },
                    { 483, "09", 77, 9, "Ariège", false },
                    { 484, "10", 77, 10, "Aube", false },
                    { 485, "11", 77, 11, "Aude", false },
                    { 486, "12", 77, 12, "Aveyron", false },
                    { 487, "13", 77, 13, "Bouches du Rhône", false },
                    { 488, "14", 77, 14, "Calvados", false },
                    { 489, "15", 77, 15, "Cantal", false },
                    { 490, "16", 77, 16, "Charente", false },
                    { 491, "17", 77, 17, "Charente Maritime", false },
                    { 492, "18", 77, 18, "Cher", false },
                    { 493, "19", 77, 19, "Corrèze", false },
                    { 494, "2A", 77, 20, "Corse du sud", false },
                    { 495, "2B", 77, 21, "Haute corse", false },
                    { 496, "21", 77, 22, "Côte-d'Or", false },
                    { 497, "22", 77, 24, "Côtes d'Armor", false },
                    { 498, "23", 77, 26, "Creuse", false },
                    { 499, "24", 77, 27, "Dordogne", false },
                    { 500, "25", 77, 28, "Doubs", false },
                    { 501, "26", 77, 29, "Drôme", false },
                    { 502, "27", 77, 30, "Eure", false },
                    { 503, "28", 77, 31, "Eure et Loir", false },
                    { 504, "29", 77, 32, "Finistère", false },
                    { 505, "30", 77, 33, "Gard", false },
                    { 506, "31", 77, 34, "Garonne (Haute)", false },
                    { 507, "32", 77, 35, "Gers", false },
                    { 508, "33", 77, 36, "Gironde", false },
                    { 509, "34", 77, 37, "Hérault", false },
                    { 510, "35", 77, 38, "Ille et Vilaine", false },
                    { 511, "36", 77, 39, "Indre", false },
                    { 512, "37", 77, 40, "Indre et Loire", false },
                    { 513, "38", 77, 41, "Isère", false },
                    { 514, "39", 77, 42, "Jura", false },
                    { 515, "40", 77, 43, "Landes", false },
                    { 516, "41", 77, 44, "Loir et Cher", false },
                    { 517, "42", 77, 45, "Loire", false },
                    { 518, "43", 77, 46, "Loire (Haute)", false },
                    { 519, "44", 77, 47, "Loire Atlantique", false },
                    { 520, "45", 77, 48, "Loiret", false },
                    { 521, "46", 77, 49, "Lot", false },
                    { 522, "47", 77, 50, "Lot et Garonne", false },
                    { 523, "48", 77, 51, "Lozère", false },
                    { 524, "49", 77, 52, "Maine et Loire", false },
                    { 525, "50", 77, 53, "Manche", false },
                    { 526, "51", 77, 54, "Marne", false },
                    { 527, "52", 77, 55, "Marne (Haute)", false },
                    { 528, "53", 77, 56, "Mayenne", false },
                    { 529, "54", 77, 57, "Meurthe et Moselle", false },
                    { 530, "55", 77, 58, "Meuse", false },
                    { 531, "56", 77, 59, "Morbihan", false },
                    { 532, "57", 77, 60, "Moselle", false },
                    { 533, "58", 77, 61, "Nièvre", false },
                    { 534, "59", 77, 62, "Nord", false },
                    { 535, "60", 77, 63, "Oise", false },
                    { 536, "61", 77, 64, "Orne", false },
                    { 537, "62", 77, 65, "Pas de Calais", false },
                    { 538, "63", 77, 66, "Puy de Dôme", false },
                    { 539, "64", 77, 67, "Pyrénées Atlantiques", false },
                    { 540, "65", 77, 68, "Pyrénées (Hautes)", false },
                    { 541, "66", 77, 69, "Pyrénées Orientales", false },
                    { 542, "67", 77, 70, "Rhin (Bas)", false },
                    { 543, "68", 77, 71, "Rhin (Haut)", false },
                    { 544, "69", 77, 72, "Rhône", false },
                    { 545, "70", 77, 73, "Saône (Haute)", false },
                    { 546, "71", 77, 74, "Saône et Loire", false },
                    { 547, "72", 77, 75, "Sarthe", false },
                    { 548, "73", 77, 76, "Savoie", false },
                    { 549, "74", 77, 77, "Savoie (Haute)", false },
                    { 550, "75", 77, 78, "Paris", false },
                    { 551, "76", 77, 79, "Seine Maritime", false },
                    { 552, "77", 77, 80, "Seine et Marne", false },
                    { 553, "78", 77, 81, "Yvelines", false },
                    { 554, "79", 77, 82, "Sèvres (Deux)", false },
                    { 555, "80", 77, 83, "Somme", false },
                    { 556, "81", 77, 84, "Tarn", false },
                    { 557, "82", 77, 85, "Tarn et Garonne", false },
                    { 558, "83", 77, 86, "Var", false },
                    { 559, "84", 77, 87, "Vaucluse", false },
                    { 560, "85", 77, 88, "Vendée", false },
                    { 561, "86", 77, 89, "Vienne", false },
                    { 562, "87", 77, 90, "Vienne (Haute)", false },
                    { 563, "88", 77, 91, "Vosges", false },
                    { 564, "89", 77, 92, "Yonne", false },
                    { 565, "90", 77, 93, "Belfort (Territoire de)", false },
                    { 566, "91", 77, 94, "Essonne", false },
                    { 567, "92", 77, 95, "Hauts de Seine", false },
                    { 568, "93", 77, 96, "Seine Saint Denis", false },
                    { 569, "94", 77, 97, "Val de Marne", false },
                    { 570, "95", 77, 98, "Val d'oise", false },
                    { 571, "971", 77, 99, "Guadeloupe", false },
                    { 572, "972", 77, 100, "Martinique", false },
                    { 573, "973", 77, 101, "Guyane", false },
                    { 574, "974", 77, 102, "Réunion", false },
                    { 575, "975", 77, 103, "Saint-Pierre-et-Miquelon", false },
                    { 576, "976", 77, 104, "Mayotte", false },
                    { 577, "984", 77, 105, "Terres Australes et Antarctiques", false },
                    { 578, "986", 77, 106, "Wallis et futuna", false },
                    { 579, "987", 77, 107, "Polynésie Française", false },
                    { 580, "988", 77, 108, "Nouvelle-Calédonie", false },
                    { 581, "", 235, 1, "Aberdeenshire", false },
                    { 582, "", 235, 1, "Anglesey/Sir Fon", false },
                    { 583, "", 235, 1, "Angus", false },
                    { 584, "", 235, 1, "Argyll and Bute", false },
                    { 585, "", 235, 1, "Ayrshire", false },
                    { 586, "", 235, 1, "Berkshire", false },
                    { 587, "", 235, 1, "Blaenau Gwent", false },
                    { 588, "", 235, 1, "Bridgend", false },
                    { 589, "", 235, 1, "Bristol", false },
                    { 590, "", 235, 1, "Buckinghamshire", false },
                    { 591, "", 235, 1, "Caerphilly", false },
                    { 592, "", 235, 1, "Cambridgeshire", false },
                    { 593, "", 235, 1, "Cardiff", false },
                    { 594, "", 235, 1, "Carmarthenshire", false },
                    { 595, "", 235, 1, "Ceredigion", false },
                    { 596, "", 235, 1, "Cheshire", false },
                    { 597, "", 235, 1, "Clackmannanshire", false },
                    { 598, "", 235, 1, "Conwy", false },
                    { 599, "", 235, 1, "Cornwall", false },
                    { 600, "", 235, 1, "County Antrim", false },
                    { 601, "", 235, 1, "County Armagh", false },
                    { 602, "", 235, 1, "County Down", false },
                    { 603, "", 235, 1, "County Fermanagh", false },
                    { 604, "", 235, 1, "County Londonderry", false },
                    { 605, "", 235, 1, "County Tyrone", false },
                    { 606, "", 235, 1, "Cumbria", false },
                    { 607, "", 235, 1, "Denbighshire", false },
                    { 608, "", 235, 1, "Derbyshire", false },
                    { 609, "", 235, 1, "Devon", false },
                    { 610, "", 235, 1, "Dorset", false },
                    { 611, "", 235, 1, "Dumfries and Galloway", false },
                    { 612, "", 235, 1, "Dunbartonshire", false },
                    { 613, "", 235, 1, "Dundee", false },
                    { 614, "", 235, 1, "Durham", false },
                    { 615, "", 235, 1, "East Lothian", false },
                    { 616, "", 235, 1, "East Riding of Yorkshire", false },
                    { 617, "", 235, 1, "East Sussex", false },
                    { 618, "", 235, 1, "Edinburgh", false },
                    { 619, "", 235, 1, "Essex", false },
                    { 620, "", 235, 1, "Falkirk", false },
                    { 621, "", 235, 1, "Fife", false },
                    { 622, "", 235, 1, "Flintshire", false },
                    { 623, "", 235, 1, "Glamorgan", false },
                    { 624, "", 235, 1, "Glasgow", false },
                    { 625, "", 235, 1, "Gloucestershire", false },
                    { 626, "", 235, 1, "Greater Manchester", false },
                    { 627, "", 235, 1, "Gwynedd", false },
                    { 628, "", 235, 1, "Hampshire", false },
                    { 629, "", 235, 1, "Hereford and Worcester", false },
                    { 630, "", 235, 1, "Hertfordshire", false },
                    { 631, "", 235, 1, "Highland", false },
                    { 632, "", 235, 1, "Inverclyde", false },
                    { 633, "", 235, 1, "Isle of Man", false },
                    { 634, "", 235, 1, "Isle of Wight", false },
                    { 635, "", 235, 1, "Kent", false },
                    { 636, "", 235, 1, "Lanarkshire", false },
                    { 637, "", 235, 1, "Lancashire", false },
                    { 638, "", 235, 1, "Leicestershire", false },
                    { 639, "", 235, 1, "Lincolnshire", false },
                    { 640, "", 235, 1, "London", false },
                    { 641, "", 235, 1, "Merseyside", false },
                    { 642, "", 235, 1, "Merthyr Tydfil", false },
                    { 643, "", 235, 1, "Middlesex", false },
                    { 644, "", 235, 1, "Midlothian", false },
                    { 645, "", 235, 1, "Monmouthshire", false },
                    { 646, "", 235, 1, "Moray", false },
                    { 647, "", 235, 1, "Neath Port Talbot", false },
                    { 648, "", 235, 1, "Newport", false },
                    { 649, "", 235, 1, "Norfolk", false },
                    { 650, "", 235, 1, "North Yorkshire", false },
                    { 651, "", 235, 1, "Northamptonshire", false },
                    { 652, "", 235, 1, "Northumberland", false },
                    { 653, "", 235, 1, "Nottinghamshire", false },
                    { 654, "", 235, 1, "Orkney", false },
                    { 655, "", 235, 1, "Oxfordshire", false },
                    { 656, "", 235, 1, "Pembrokeshire", false },
                    { 657, "", 235, 1, "Perth and Kinross", false },
                    { 658, "", 235, 1, "Powys", false },
                    { 659, "", 235, 1, "Renfrewshire", false },
                    { 660, "", 235, 1, "Rhondda Cynon Taff", false },
                    { 661, "", 235, 1, "Rutland", false },
                    { 662, "", 235, 1, "Scottish Borders", false },
                    { 663, "", 235, 1, "Shetland Isles", false },
                    { 664, "", 235, 1, "Shropshire", false },
                    { 665, "", 235, 1, "Somerset", false },
                    { 666, "", 235, 1, "South Yorkshire", false },
                    { 667, "", 235, 1, "Staffordshire", false },
                    { 668, "", 235, 1, "Stirlingshire", false },
                    { 669, "", 235, 1, "Suffolk", false },
                    { 670, "", 235, 1, "Surrey", false },
                    { 671, "", 235, 1, "Swansea", false },
                    { 672, "", 235, 1, "Torfaen", false },
                    { 673, "", 235, 1, "Tyne and Wear", false },
                    { 674, "", 235, 1, "Warwickshire", false },
                    { 675, "", 235, 1, "West Lothian", false },
                    { 676, "", 235, 1, "West Midlands", false },
                    { 677, "", 235, 1, "West Sussex", false },
                    { 678, "", 235, 1, "West Yorkshire", false },
                    { 679, "", 235, 1, "Western Isles", false },
                    { 680, "", 235, 1, "Wiltshire", false },
                    { 681, "", 235, 1, "Wrexham", false },
                    { 682, "ΑΙΤ", 87, 1, "ΑΙΤΩΛΟΑΚΑΡΝΑΝΙΑΣ", false },
                    { 683, "ΑΡΓ", 87, 2, "ΑΡΓΟΛΙΔΑΣ", false },
                    { 684, "ΑΡΚ", 87, 3, "ΑΡΚΑΔΙΑΣ", false },
                    { 685, "ΑΡΤ", 87, 4, "ΑΡΤΑΣ", false },
                    { 686, "ΑΤΤ", 87, 5, "ΑΤΤΙΚΗΣ", false },
                    { 687, "ΑΧΑ", 87, 6, "ΑΧΑΙΑΣ", false },
                    { 688, "ΒΟΙ", 87, 7, "ΒΟΙΩΤΙΑΣ", false },
                    { 689, "ΓΡΕ", 87, 8, "ΓΡΕΒΕΝΩΝ", false },
                    { 690, "ΔΡΑ", 87, 9, "ΔΡΑΜΑΣ", false },
                    { 691, "ΔΩΔ", 87, 10, "ΔΩΔΕΚΑΝΗΣΟΥ", false },
                    { 692, "ΕΒΡ", 87, 11, "ΕΒΡΟΥ", false },
                    { 693, "ΕΥΒ", 87, 12, "ΕΥΒΟΙΑΣ", false },
                    { 694, "ΕΥΡ", 87, 13, "ΕΥΡΥΤΑΝΙΑΣ", false },
                    { 695, "ΖΑΚ", 87, 14, "ΖΑΚΥΝΘΟΥ", false },
                    { 696, "ΗΛΕ", 87, 15, "ΗΛΕΙΑΣ", false },
                    { 697, "ΗΜΑ", 87, 16, "ΗΜΑΘΙΑΣ", false },
                    { 698, "ΗΡΑ", 87, 17, "ΗΡΑΚΛΕΙΟΥ", false },
                    { 699, "ΘΕΣ", 87, 18, "ΘΕΣΠΡΩΤΙΑΣ", false },
                    { 700, "ΘΕΣ", 87, 19, "ΘΕΣΣΑΛΟΝΙΚΗΣ", false },
                    { 701, "ΙΩΑ", 87, 20, "ΙΩΑΝΝΙΝΩΝ", false },
                    { 702, "ΚΑΒ", 87, 21, "ΚΑΒΑΛΑΣ", false },
                    { 703, "ΚΑΡ", 87, 22, "ΚΑΡΔΙΤΣΑΣ", false },
                    { 704, "ΚΑΣ", 87, 23, "ΚΑΣΤΟΡΙΑΣ", false },
                    { 705, "ΚΕΡ", 87, 24, "ΚΕΡΚΥΡΑΣ", false },
                    { 706, "ΚΕΦ", 87, 25, "ΚΕΦΑΛΛΗΝΙΑΣ", false },
                    { 707, "ΚΙΛ", 87, 26, "ΚΙΛΚΙΣ", false },
                    { 708, "ΚΟΖ", 87, 27, "ΚΟΖΑΝΗΣ", false },
                    { 709, "ΚΟΡ", 87, 28, "ΚΟΡΙΝΘΙΑΣ", false },
                    { 710, "ΚΥΚ", 87, 29, "ΚΥΚΛΑΔΩΝ", false },
                    { 711, "ΛΑΚ", 87, 30, "ΛΑΚΩΝΙΑΣ", false },
                    { 712, "ΛΑΡ", 87, 31, "ΛΑΡΙΣΑΣ", false },
                    { 713, "ΛΑΣ", 87, 32, "ΛΑΣΙΘΙΟΥ", false },
                    { 714, "ΛΕΣ", 87, 33, "ΛΕΣΒΟΥ", false },
                    { 715, "ΛΕΥ", 87, 34, "ΛΕΥΚΑΔΑΣ", false },
                    { 716, "ΜΑΓ", 87, 35, "ΜΑΓΝΗΣΙΑΣ", false },
                    { 717, "ΜΕΣ", 87, 36, "ΜΕΣΣΗΝΙΑΣ", false },
                    { 718, "ΞΑΝ", 87, 37, "ΞΑΝΘΗΣ", false },
                    { 719, "ΠΕΛ", 87, 38, "ΠΕΛΛΗΣ", false },
                    { 720, "ΠΙΕ", 87, 39, "ΠΙΕΡΙΑΣ", false },
                    { 721, "ΠΡΕ", 87, 40, "ΠΡΕΒΕΖΑΣ", false },
                    { 722, "ΡΕΘ", 87, 41, "ΡΕΘΥΜΝΗΣ", false },
                    { 723, "ΡΟΔ", 87, 42, "ΡΟΔΟΠΗΣ", false },
                    { 724, "ΣΑΜ", 87, 43, "ΣΑΜΟΥ", false },
                    { 725, "ΣΕΡ", 87, 44, "ΣΕΡΡΩΝ", false },
                    { 726, "ΤΡΙ", 87, 45, "ΤΡΙΚΑΛΩΝ", false },
                    { 727, "ΦΘΙ", 87, 46, "ΦΘΙΩΤΙΔΑΣ", false },
                    { 728, "ΦΛΩ", 87, 47, "ΦΛΩΡΙΝΑΣ", false },
                    { 729, "ΦΩΚ", 87, 48, "ΦΩΚΙΔΑΣ", false },
                    { 730, "ΧΑΛ", 87, 49, "ΧΑΛΚΙΔΙΚΗΣ", false },
                    { 731, "ΧΑΝ", 87, 50, "ΧΑΝΙΩΝ", false },
                    { 732, "ΧΙΟ", 87, 51, "ΧΙΟΥ", false },
                    { 733, "GZG", 56, 0, "Grad Zagreb", false },
                    { 734, "BBŽ", 56, 1, "Bjelovarsko-bilogorska", false },
                    { 735, "BPŽ", 56, 1, "Brodsko-posavska", false },
                    { 736, "DNŽ", 56, 1, "Dubrovačko-neretvanska", false },
                    { 737, "IŽ", 56, 1, "Istarska", false },
                    { 738, "KŽ", 56, 1, "Karlovačka", false },
                    { 739, "KKŽ", 56, 1, "Koprivničko-križevačka", false },
                    { 740, "KZŽ", 56, 1, "Krapinsko-zagorska", false },
                    { 741, "LSŽ", 56, 1, "Ličko-senjska", false },
                    { 742, "MŽ", 56, 1, "Međimurska", false },
                    { 743, "OBŽ", 56, 1, "Osječko-baranjska", false },
                    { 744, "PSŽ", 56, 1, "Požeško-slavonska", false },
                    { 745, "PGŽ", 56, 1, "Primorsko-goranska", false },
                    { 746, "SMŽ", 56, 1, "Sisačko-moslavačka", false },
                    { 747, "SDŽ", 56, 1, "Splitsko-dalmatinska", false },
                    { 748, "ŠKŽ", 56, 1, "Šibensko-kninska", false },
                    { 749, "VŽ", 56, 1, "Varaždinska", false },
                    { 750, "VPŽ", 56, 1, "Virovitičko-podravska", false },
                    { 751, "VSŽ", 56, 1, "Vukovarsko-srijemska", false },
                    { 752, "ZDŽ", 56, 1, "Zadarska", false },
                    { 753, "ZGŽ", 56, 1, "Zagrebačka", false },
                    { 754, "BU", 102, 1, "Budapest", false },
                    { 755, "BK", 102, 2, "Bács-Kiskun", false },
                    { 756, "BA", 102, 3, "Baranya", false },
                    { 757, "BE", 102, 4, "Békés", false },
                    { 758, "BZ", 102, 5, "Borsod-Abaúj-Zemplén", false },
                    { 759, "CS", 102, 6, "Csongrád", false },
                    { 760, "FE", 102, 7, "Fejér", false },
                    { 761, "GS", 102, 8, "Győr-Moson-Sopron", false },
                    { 762, "HB", 102, 9, "Hajdú-Bihar", false },
                    { 763, "HE", 102, 10, "Heves", false },
                    { 764, "JN", 102, 11, "Jász-Nagykun-Szolnok", false },
                    { 765, "KE", 102, 12, "Komárom-Esztergom", false },
                    { 766, "NO", 102, 13, "Nógrád", false },
                    { 767, "PE", 102, 14, "Pest", false },
                    { 768, "SO", 102, 15, "Somogy", false },
                    { 769, "SZ", 102, 16, "Szabolcs-Szatmár-Bereg", false },
                    { 770, "TO", 102, 17, "Tolna", false },
                    { 771, "VA", 102, 18, "Vas", false },
                    { 772, "VE", 102, 19, "Veszprém", false },
                    { 773, "ZA", 102, 20, "Zala", false },
                    { 774, "", 105, 1, "Aceh", false },
                    { 775, "", 105, 2, "Bali", false },
                    { 776, "", 105, 3, "Banten", false },
                    { 777, "", 105, 4, "Bengkulu", false },
                    { 778, "", 105, 5, "Gorontalo", false },
                    { 779, "", 105, 6, "Jakarta", false },
                    { 780, "", 105, 7, "Jambi", false },
                    { 781, "", 105, 8, "Jawa Barat", false },
                    { 782, "", 105, 9, "Jawa Tengah", false },
                    { 783, "", 105, 10, "Jawa Timur", false },
                    { 784, "", 105, 11, "Kalimantan Barat", false },
                    { 785, "", 105, 12, "Kalimantan Selatan", false },
                    { 786, "", 105, 13, "Kalimantan Tengah", false },
                    { 787, "", 105, 14, "Kalimantan Timur", false },
                    { 788, "", 105, 15, "Kalimantan Utara", false },
                    { 789, "", 105, 16, "Kepulauan Bangka Belitung", false },
                    { 790, "", 105, 17, "Kepulauan Riau", false },
                    { 791, "", 105, 18, "Lampung", false },
                    { 792, "", 105, 19, "Maluku", false },
                    { 793, "", 105, 20, "Maluku Utara", false },
                    { 794, "", 105, 21, "Nusa Tenggara Barat", false },
                    { 795, "", 105, 22, "Nusa Tenggara Timur", false },
                    { 796, "", 105, 23, "Papua", false },
                    { 797, "", 105, 24, "Papua Barat", false },
                    { 798, "", 105, 25, "Riau", false },
                    { 799, "", 105, 26, "Sulawesi Barat", false },
                    { 800, "", 105, 27, "Sulawesi Selatan", false },
                    { 801, "", 105, 28, "Sulawesi Tengah", false },
                    { 802, "", 105, 29, "Sulawesi Tenggara", false },
                    { 803, "", 105, 30, "Sulawesi Utara", false },
                    { 804, "", 105, 31, "Sumatera Barat", false },
                    { 805, "", 105, 32, "Sumatera Selatan", false },
                    { 806, "", 105, 33, "Sumatera Utara", false },
                    { 807, "", 105, 34, "Yogyakarta", false },
                    { 808, "", 108, 1, "County Carlow", false },
                    { 809, "", 108, 2, "County Cavan", false },
                    { 810, "", 108, 3, "County Clare", false },
                    { 811, "", 108, 4, "County Cork", false },
                    { 812, "", 108, 5, "County Donegal", false },
                    { 813, "", 108, 6, "County Dublin", false },
                    { 814, "", 108, 7, "County Galway", false },
                    { 815, "", 108, 8, "County Kerry", false },
                    { 816, "", 108, 9, "County Kildare", false },
                    { 817, "", 108, 10, "County Kilkenny", false },
                    { 818, "", 108, 11, "County Laois", false },
                    { 819, "", 108, 12, "County Leitrim", false },
                    { 820, "", 108, 13, "County Limerick", false },
                    { 821, "", 108, 14, "County Longford", false },
                    { 822, "", 108, 15, "County Louth", false },
                    { 823, "", 108, 16, "County Mayo", false },
                    { 824, "", 108, 17, "County Meath", false },
                    { 825, "", 108, 18, "County Monaghan", false },
                    { 826, "", 108, 19, "County Offaly", false },
                    { 827, "", 108, 20, "County Roscommon", false },
                    { 828, "", 108, 21, "County Sligo", false },
                    { 829, "", 108, 22, "County Tipperary", false },
                    { 830, "", 108, 23, "County Waterford", false },
                    { 831, "", 108, 24, "County Westmeath", false },
                    { 832, "", 108, 25, "County Wexford", false },
                    { 833, "", 108, 26, "County Wicklow", false },
                    { 834, "AP", 104, 1, "Andhra Pradesh", false },
                    { 835, "AR", 104, 1, "Arunachal Pradesh", false },
                    { 836, "AS", 104, 1, "Assam", false },
                    { 837, "BR", 104, 1, "Bihar", false },
                    { 838, "CT", 104, 1, "Chhattisgarh", false },
                    { 839, "GA", 104, 1, "Goa", false },
                    { 840, "GJ", 104, 1, "Gujarat", false },
                    { 841, "HR", 104, 1, "Haryana", false },
                    { 842, "HP", 104, 1, "Himachal Pradesh", false },
                    { 843, "JK", 104, 1, "Jammu and Kashmir", false },
                    { 844, "JH", 104, 1, "Jharkhand", false },
                    { 845, "KA", 104, 1, "Karnataka", false },
                    { 846, "KL", 104, 1, "Kerala", false },
                    { 847, "MP", 104, 1, "Madhya Pradesh", false },
                    { 848, "MH", 104, 1, "Maharashtra", false },
                    { 849, "MN", 104, 1, "Manipur", false },
                    { 850, "ML", 104, 1, "Meghalaya", false },
                    { 851, "MZ", 104, 1, "Mizoram", false },
                    { 852, "NL", 104, 1, "Nagaland", false },
                    { 853, "OR", 104, 1, "Odisha", false },
                    { 854, "PB", 104, 1, "Punjab", false },
                    { 855, "RJ", 104, 1, "Rajasthan", false },
                    { 856, "SK", 104, 1, "Sikkim", false },
                    { 857, "TN", 104, 1, "Tamil Nadu", false },
                    { 858, "TG", 104, 1, "Telangana", false },
                    { 859, "TR", 104, 1, "Tripura", false },
                    { 860, "UT", 104, 1, "Uttarakhand", false },
                    { 861, "UP", 104, 1, "Uttar Pradesh", false },
                    { 862, "WB", 104, 1, "West Bengal", false },
                    { 863, "AN", 104, 1, "Andaman and Nicobar Islands", false },
                    { 864, "CH", 104, 1, "Chandigarh", false },
                    { 865, "DN", 104, 1, "Dadra and Nagar Haveli", false },
                    { 866, "DD", 104, 1, "Daman and Diu", false },
                    { 867, "DL", 104, 1, "Delhi", false },
                    { 868, "LD", 104, 1, "Lakshadweep", false },
                    { 869, "PY", 104, 1, "Puducherry", false },
                    { 870, "", 106, 0, "آذربایجان شرقی", false },
                    { 871, "", 106, 0, "آذربایجان غربی", false },
                    { 872, "", 106, 0, "اردبیل", false },
                    { 873, "", 106, 0, "اصفهان", false },
                    { 874, "", 106, 0, "البرز", false },
                    { 875, "", 106, 0, "ایلام", false },
                    { 876, "", 106, 0, "بوشهر", false },
                    { 877, "", 106, 0, "تهران", false },
                    { 878, "", 106, 0, "چهارمحال و بختیاری", false },
                    { 879, "", 106, 0, "خراسان جنوبی", false },
                    { 880, "", 106, 0, "خراسان رضوی", false },
                    { 881, "", 106, 0, "خراسان شمالی", false },
                    { 882, "", 106, 0, "خوزستان", false },
                    { 883, "", 106, 0, "زنجان", false },
                    { 884, "", 106, 0, "سمنان", false },
                    { 885, "", 106, 0, "سیستان و بلوچستان", false },
                    { 886, "", 106, 0, "فارس", false },
                    { 887, "", 106, 0, "قزوین", false },
                    { 888, "", 106, 0, "قم", false },
                    { 889, "", 106, 0, "کردستان", false },
                    { 890, "", 106, 0, "کرمان", false },
                    { 891, "", 106, 0, "کرمانشاه", false },
                    { 892, "", 106, 0, "کهگیلویه و بویراحمد", false },
                    { 893, "", 106, 0, "گلستان", false },
                    { 894, "", 106, 0, "گیلان", false },
                    { 895, "", 106, 0, "لرستان", false },
                    { 896, "", 106, 0, "مازندران", false },
                    { 897, "", 106, 0, "مرکزی", false },
                    { 898, "", 106, 0, "هرمزگان", false },
                    { 899, "", 106, 0, "همدان", false },
                    { 900, "", 106, 0, "یزد", false },
                    { 901, "", 103, 0, "Höfuðborgarsvæðið", false },
                    { 902, "", 103, 0, "Suðurnes", false },
                    { 903, "", 103, 0, "Vesturland", false },
                    { 904, "", 103, 0, "Vestfirðir", false },
                    { 905, "", 103, 0, "Norðurland vestra", false },
                    { 906, "", 103, 0, "Norðurland eystra", false },
                    { 907, "", 103, 0, "Austurland", false },
                    { 908, "", 103, 0, "Suðurland", false },
                    { 909, "AG", 111, 1, "Agrigento", false },
                    { 910, "AL", 111, 1, "Alessandria", false },
                    { 911, "AN", 111, 1, "Ancona", false },
                    { 912, "AO", 111, 1, "Aosta", false },
                    { 913, "AR", 111, 1, "Arezzo", false },
                    { 914, "AP", 111, 1, "Ascoli Piceno", false },
                    { 915, "AT", 111, 1, "Asti", false },
                    { 916, "AV", 111, 1, "Avellino", false },
                    { 917, "BA", 111, 1, "Bari", false },
                    { 918, "BT", 111, 1, "Barletta-Andria-Trani", false },
                    { 919, "BL", 111, 1, "Belluno", false },
                    { 920, "BN", 111, 1, "Benevento", false },
                    { 921, "BG", 111, 1, "Bergamo", false },
                    { 922, "BI", 111, 1, "Biella", false },
                    { 923, "BO", 111, 1, "Bologna", false },
                    { 924, "BZ", 111, 1, "Bolzano", false },
                    { 925, "BS", 111, 1, "Brescia", false },
                    { 926, "BR", 111, 1, "Brindisi", false },
                    { 927, "CA", 111, 1, "Cagliari", false },
                    { 928, "CL", 111, 1, "Caltanissetta", false },
                    { 929, "CB", 111, 1, "Campobasso", false },
                    { 930, "CI", 111, 1, "Carbonia-Iglesias", false },
                    { 931, "CE", 111, 1, "Caserta", false },
                    { 932, "CT", 111, 1, "Catania", false },
                    { 933, "CZ", 111, 1, "Catanzaro", false },
                    { 934, "CH", 111, 1, "Chieti", false },
                    { 935, "CO", 111, 1, "Como", false },
                    { 936, "CS", 111, 1, "Cosenza", false },
                    { 937, "CR", 111, 1, "Cremona", false },
                    { 938, "KR", 111, 1, "Crotone", false },
                    { 939, "CN", 111, 1, "Cuneo", false },
                    { 940, "EN", 111, 1, "Enna", false },
                    { 941, "FM", 111, 1, "Fermo", false },
                    { 942, "FE", 111, 1, "Ferrara", false },
                    { 943, "FI", 111, 1, "Firenze", false },
                    { 944, "FG", 111, 1, "Foggia", false },
                    { 945, "FC", 111, 1, "Forlì-Cesena", false },
                    { 946, "FR", 111, 1, "Frosinone", false },
                    { 947, "GE", 111, 1, "Genova", false },
                    { 948, "GO", 111, 1, "Gorizia", false },
                    { 949, "GR", 111, 1, "Grosseto", false },
                    { 950, "IM", 111, 1, "Imperia", false },
                    { 951, "IS", 111, 1, "Isernia", false },
                    { 952, "SP", 111, 1, "La Spezia", false },
                    { 953, "AQ", 111, 1, "L'Aquila", false },
                    { 954, "LT", 111, 1, "Latina", false },
                    { 955, "LE", 111, 1, "Lecce", false },
                    { 956, "LC", 111, 1, "Lecco", false },
                    { 957, "LI", 111, 1, "Livorno", false },
                    { 958, "LO", 111, 1, "Lodi", false },
                    { 959, "LU", 111, 1, "Lucca", false },
                    { 960, "MC", 111, 1, "Macerata", false },
                    { 961, "MN", 111, 1, "Mantova", false },
                    { 962, "MS", 111, 1, "Massa-Carrara", false },
                    { 963, "MT", 111, 1, "Matera", false },
                    { 964, "VS", 111, 1, "Medio Campidano", false },
                    { 965, "ME", 111, 1, "Messina", false },
                    { 966, "MI", 111, 1, "Milano", false },
                    { 967, "MO", 111, 1, "Modena", false },
                    { 968, "MB", 111, 1, "Monza e della Brianza", false },
                    { 969, "NA", 111, 1, "Napoli", false },
                    { 970, "NO", 111, 1, "Novara", false },
                    { 971, "NU", 111, 1, "Nuoro", false },
                    { 972, "OG", 111, 1, "Ogliastra", false },
                    { 973, "OT", 111, 1, "Olbia-Tempio", false },
                    { 974, "OR", 111, 1, "Oristano", false },
                    { 975, "PD", 111, 1, "Padova", false },
                    { 976, "PA", 111, 1, "Palermo", false },
                    { 977, "PR", 111, 1, "Parma", false },
                    { 978, "PV", 111, 1, "Pavia", false },
                    { 979, "PG", 111, 1, "Perugia", false },
                    { 980, "PU", 111, 1, "Pesaro e Urbino", false },
                    { 981, "PE", 111, 1, "Pescara", false },
                    { 982, "PC", 111, 1, "Piacenza", false },
                    { 983, "PI", 111, 1, "Pisa", false },
                    { 984, "PT", 111, 1, "Pistoia", false },
                    { 985, "PN", 111, 1, "Pordenone", false },
                    { 986, "PZ", 111, 1, "Potenza", false },
                    { 987, "PO", 111, 1, "Prato", false },
                    { 988, "RG", 111, 1, "Ragusa", false },
                    { 989, "RA", 111, 1, "Ravenna", false },
                    { 990, "RC", 111, 1, "Reggio Calabria", false },
                    { 991, "RE", 111, 1, "Reggio Emilia", false },
                    { 992, "RI", 111, 1, "Rieti", false },
                    { 993, "RN", 111, 1, "Rimini", false },
                    { 994, "RM", 111, 1, "Roma", false },
                    { 995, "RO", 111, 1, "Rovigo", false },
                    { 996, "SA", 111, 1, "Salerno", false },
                    { 997, "SS", 111, 1, "Sassari", false },
                    { 998, "SV", 111, 1, "Savona", false },
                    { 999, "SI", 111, 1, "Siena", false },
                    { 1000, "SR", 111, 1, "Siracusa", false },
                    { 1001, "SO", 111, 1, "Sondrio", false },
                    { 1002, "TA", 111, 1, "Taranto", false },
                    { 1003, "TE", 111, 1, "Teramo", false },
                    { 1004, "TR", 111, 1, "Terni", false },
                    { 1005, "TO", 111, 1, "Torino", false },
                    { 1006, "TP", 111, 1, "Trapani", false },
                    { 1007, "TN", 111, 1, "Trento", false },
                    { 1008, "TV", 111, 1, "Treviso", false },
                    { 1009, "TS", 111, 1, "Trieste", false },
                    { 1010, "UD", 111, 1, "Udine", false },
                    { 1011, "VA", 111, 1, "Varese", false },
                    { 1012, "VE", 111, 1, "Venezia", false },
                    { 1013, "VB", 111, 1, "Verbano-Cusio-Ossola", false },
                    { 1014, "VC", 111, 1, "Vercelli", false },
                    { 1015, "VR", 111, 1, "Verona", false },
                    { 1016, "VV", 111, 1, "Vibo Valentia", false },
                    { 1017, "VI", 111, 1, "Vicenza", false },
                    { 1018, "VT", 111, 1, "Viterbo", false },
                    { 1019, "", 121, 0, "Al Asimah", false },
                    { 1020, "", 121, 0, "Hawalli", false },
                    { 1021, "", 121, 0, "Al Farwaniya", false },
                    { 1022, "", 121, 0, "Mubarak Al Kabeer", false },
                    { 1023, "", 121, 0, "Al Ahmadi", false },
                    { 1024, "", 121, 0, "Al Jahraa", false },
                    { 1025, "", 130, 0, "Alytaus apskritis", false },
                    { 1026, "", 130, 0, "Kauno apskritis", false },
                    { 1027, "", 130, 0, "Klaipėdos apskritis", false },
                    { 1028, "", 130, 0, "Marijampolės apskritis", false },
                    { 1029, "", 130, 0, "Panevėžio apskritis", false },
                    { 1030, "", 130, 0, "Šiaulių apskritis", false },
                    { 1031, "", 130, 0, "Tauragės apskritis", false },
                    { 1032, "", 130, 0, "Telšių apskritis", false },
                    { 1033, "", 130, 0, "Utenos apskritis", false },
                    { 1034, "", 130, 0, "Vilniaus apskritis", false },
                    { 1035, "", 131, 0, "Capellen", false },
                    { 1036, "", 131, 0, "Clerveaux", false },
                    { 1037, "", 131, 0, "Diekirch", false },
                    { 1038, "", 131, 0, "Echternach", false },
                    { 1039, "", 131, 0, "Esch-Sur-Azette", false },
                    { 1040, "", 131, 0, "Greven-Macher", false },
                    { 1041, "", 131, 0, "Luxembourg Campagne", false },
                    { 1042, "", 131, 0, "Mersch", false },
                    { 1043, "", 131, 0, "Redange", false },
                    { 1044, "", 131, 0, "Remich", false },
                    { 1045, "", 131, 0, "Vianden", false },
                    { 1046, "", 131, 0, "Wiltz", false },
                    { 1047, "", 152, 0, "Agadir", false },
                    { 1048, "", 152, 0, "Beni mellal", false },
                    { 1049, "", 152, 0, "Berkane", false },
                    { 1050, "", 152, 0, "Casablanca", false },
                    { 1051, "", 152, 0, "El jadida", false },
                    { 1052, "", 152, 0, "Fes", false },
                    { 1053, "", 152, 0, "Inezgane", false },
                    { 1054, "", 152, 0, "Kenitra", false },
                    { 1055, "", 152, 0, "Khemisset", false },
                    { 1056, "", 152, 0, "Khenifra", false },
                    { 1057, "", 152, 0, "Khouribga", false },
                    { 1058, "", 152, 0, "Laayoune", false },
                    { 1059, "", 152, 0, "Marrakech", false },
                    { 1060, "", 152, 0, "Meknes", false },
                    { 1061, "", 152, 0, "Mohammedia", false },
                    { 1062, "", 152, 0, "Nador", false },
                    { 1063, "", 152, 0, "Oujda", false },
                    { 1064, "", 152, 0, "Rabat", false },
                    { 1065, "", 152, 0, "Safi", false },
                    { 1066, "", 152, 0, "Sale", false },
                    { 1067, "", 152, 0, "Tanger", false },
                    { 1068, "", 152, 0, "Taza", false },
                    { 1069, "", 152, 0, "Temara", false },
                    { 1070, "", 152, 0, "Tetouan", false },
                    { 1071, "БН", 149, 1, "Улаанбаатар хот - Багануур дүүрэг", false },
                    { 1072, "БХ", 149, 1, "Улаанбаатар хот - Багахангай дүүрэг", false },
                    { 1073, "БГ", 149, 1, "Улаанбаатар хот - Баянгол дүүрэг", false },
                    { 1074, "БЗ", 149, 1, "Улаанбаатар хот - Баянзүрх дүүрэг", false },
                    { 1075, "НА", 149, 1, "Улаанбаатар хот - Налайх дүүрэг", false },
                    { 1076, "СХ", 149, 1, "Улаанбаатар хот - Сонгино хайрхан дүүрэг", false },
                    { 1077, "СБ", 149, 1, "Улаанбаатар хот - Сүхбаатар дүүрэг", false },
                    { 1078, "ХУ", 149, 1, "Улаанбаатар хот - Хан-Уул дүүрэг", false },
                    { 1079, "ЧИ", 149, 1, "Улаанбаатар хот - Чингэлтэй дүүрэг", false },
                    { 1080, "АР", 149, 2, "Архангай аймаг", false },
                    { 1081, "БӨ", 149, 2, "Баян-Өлгий аймаг", false },
                    { 1082, "БХ", 149, 2, "Баянхонгор аймаг", false },
                    { 1083, "БУ", 149, 2, "Булган аймаг", false },
                    { 1084, "ӨВ", 149, 2, "Өвөрхангай аймаг", false },
                    { 1085, "ГА", 149, 2, "Говь-Алтай аймаг", false },
                    { 1086, "ГС", 149, 2, "Говьсүмбэр аймаг", false },
                    { 1087, "ДА", 149, 2, "Дархан-Уул аймаг", false },
                    { 1088, "ДГ", 149, 2, "Дорноговь аймаг", false },
                    { 1089, "ДО", 149, 2, "Дорнод аймаг", false },
                    { 1090, "ДУ", 149, 2, "Дундговь аймаг", false },
                    { 1091, "ЗА", 149, 2, "Завхан аймаг", false },
                    { 1092, "ӨМ", 149, 2, "Өмнөговь аймаг", false },
                    { 1093, "ОР", 149, 2, "Орхон аймаг", false },
                    { 1094, "СҮ", 149, 2, "Сүхбаатар аймаг", false },
                    { 1095, "СЭ", 149, 2, "Сэлэнгэ аймаг", false },
                    { 1096, "ТӨ", 149, 2, "Төв аймаг", false },
                    { 1097, "УВ", 149, 2, "Увс аймаг", false },
                    { 1098, "ХӨ", 149, 2, "Хөвсгөл аймаг", false },
                    { 1099, "ХО", 149, 2, "Ховд аймаг", false },
                    { 1100, "ХЭ", 149, 2, "Хэнтий аймаг", false },
                    { 1101, "", 145, 0, "Aguascalientes", false },
                    { 1102, "", 145, 0, "Baja California", false },
                    { 1103, "", 145, 0, "Baja California Sur", false },
                    { 1104, "", 145, 0, "Campeche", false },
                    { 1105, "", 145, 0, "Chiapas", false },
                    { 1106, "", 145, 0, "Chihuahua", false },
                    { 1107, "", 145, 0, "Coahuila", false },
                    { 1108, "", 145, 0, "Colima", false },
                    { 1109, "", 145, 0, "Distrito Federal", false },
                    { 1110, "", 145, 0, "Durango", false },
                    { 1111, "", 145, 0, "Estado de México", false },
                    { 1112, "", 145, 0, "Guanajuato", false },
                    { 1113, "", 145, 0, "Guerrero", false },
                    { 1114, "", 145, 0, "Hidalgo", false },
                    { 1115, "", 145, 0, "Jalisco", false },
                    { 1116, "", 145, 0, "Michoacán", false },
                    { 1117, "", 145, 0, "Morelos", false },
                    { 1118, "", 145, 0, "Nayarit", false },
                    { 1119, "", 145, 0, "Nuevo León", false },
                    { 1120, "", 145, 0, "Oaxaca", false },
                    { 1121, "", 145, 0, "Puebla", false },
                    { 1122, "", 145, 0, "Querétaro", false },
                    { 1123, "", 145, 0, "Quintana Roo", false },
                    { 1124, "", 145, 0, "San Luis Potosí", false },
                    { 1125, "", 145, 0, "Sinaloa", false },
                    { 1126, "", 145, 0, "Sonora", false },
                    { 1127, "", 145, 0, "Tabasco", false },
                    { 1128, "", 145, 0, "Tamaulipas", false },
                    { 1129, "", 145, 0, "Tlaxcala", false },
                    { 1130, "", 145, 0, "Veracruz", false },
                    { 1131, "", 145, 0, "Yucatán", false },
                    { 1132, "", 145, 0, "Zacatecas", false },
                    { 1133, "JHR", 136, 0, "Johor", false },
                    { 1134, "KDH", 136, 0, "Kedah", false },
                    { 1135, "KTN", 136, 0, "Kelantan", false },
                    { 1136, "KUL", 136, 0, "Kuala Lumpur", false },
                    { 1137, "LBN", 136, 0, "Labuan", false },
                    { 1138, "MLK", 136, 0, "Melaka", false },
                    { 1139, "NSN", 136, 0, "Negeri Sembilan", false },
                    { 1140, "PHG", 136, 0, "Pahang", false },
                    { 1141, "PRK", 136, 0, "Perak", false },
                    { 1142, "PLS", 136, 0, "Perlis", false },
                    { 1143, "PNG", 136, 0, "Pulau Pinang", false },
                    { 1144, "PJY", 136, 0, "Putrajaya", false },
                    { 1145, "SBH", 136, 0, "Sabah", false },
                    { 1146, "SWK", 136, 0, "Sarawak", false },
                    { 1147, "SGR", 136, 0, "Selangor", false },
                    { 1148, "TRG", 136, 0, "Terengganu", false },
                    { 1149, "", 163, 0, "Abia", false },
                    { 1150, "", 163, 0, "Adamawa", false },
                    { 1151, "", 163, 0, "Akwa Ibom", false },
                    { 1152, "", 163, 0, "Anambra", false },
                    { 1153, "", 163, 0, "Bauchi", false },
                    { 1154, "", 163, 0, "Bayelsa", false },
                    { 1155, "", 163, 0, "Benue", false },
                    { 1156, "", 163, 0, "Borno", false },
                    { 1157, "", 163, 0, "Cross River", false },
                    { 1158, "", 163, 0, "Delta", false },
                    { 1159, "", 163, 0, "Ebonyi", false },
                    { 1160, "", 163, 0, "Edo", false },
                    { 1161, "", 163, 0, "Enugu", false },
                    { 1162, "", 163, 0, "Ekiti", false },
                    { 1163, "", 163, 0, "FCT", false },
                    { 1164, "", 163, 0, "Gombe", false },
                    { 1165, "", 163, 0, "Imo", false },
                    { 1166, "", 163, 0, "Jigawa", false },
                    { 1167, "", 163, 0, "Kaduna", false },
                    { 1168, "", 163, 0, "Kano", false },
                    { 1169, "", 163, 0, "Katsina", false },
                    { 1170, "", 163, 0, "Kebbi", false },
                    { 1171, "", 163, 0, "Kogi", false },
                    { 1172, "", 163, 0, "Kwara", false },
                    { 1173, "", 163, 0, "Lagos", false },
                    { 1174, "", 163, 0, "Nasarawa", false },
                    { 1175, "", 163, 0, "Niger", false },
                    { 1176, "", 163, 0, "Ogun", false },
                    { 1177, "", 163, 0, "Ondo", false },
                    { 1178, "", 163, 0, "Osun", false },
                    { 1179, "", 163, 0, "Oyo", false },
                    { 1180, "", 163, 0, "Plateau", false },
                    { 1181, "", 163, 0, "Rivers", false },
                    { 1182, "", 163, 0, "Sokoto", false },
                    { 1183, "", 163, 0, "Taraba", false },
                    { 1184, "", 163, 0, "Yobe", false },
                    { 1185, "", 163, 0, "Zamafara", false },
                    { 1186, "DR", 158, 0, "Drenthe", false },
                    { 1187, "FL", 158, 0, "Flevoland", false },
                    { 1188, "FR", 158, 0, "Friesland", false },
                    { 1189, "GD", 158, 0, "Gelderland", false },
                    { 1190, "GR", 158, 0, "Groningen", false },
                    { 1191, "LB", 158, 0, "Limburg", false },
                    { 1192, "NB", 158, 0, "Noord-Brabant", false },
                    { 1193, "NH", 158, 0, "Noord-Holland", false },
                    { 1194, "OV", 158, 0, "Overijssel", false },
                    { 1195, "UT", 158, 0, "Utrecht", false },
                    { 1196, "ZL", 158, 0, "Zeeland", false },
                    { 1197, "ZH", 158, 0, "Zuid-Holland", false },
                    { 1198, "01", 167, 1, "Østfold", false },
                    { 1199, "02", 167, 2, "Akershus", false },
                    { 1200, "03", 167, 3, "Oslo", false },
                    { 1201, "04", 167, 4, "Hedmark", false },
                    { 1202, "05", 167, 5, "Oppland", false },
                    { 1203, "06", 167, 6, "Buskerud", false },
                    { 1204, "07", 167, 7, "Vestfold", false },
                    { 1205, "08", 167, 8, "Telemark", false },
                    { 1206, "09", 167, 9, "Aust-Agder", false },
                    { 1207, "10", 167, 10, "Vest-Agder", false },
                    { 1208, "11", 167, 11, "Rogaland", false },
                    { 1209, "12", 167, 12, "Hordaland", false },
                    { 1210, "14", 167, 14, "Sogn og Fjordane", false },
                    { 1211, "15", 167, 15, "Møre og Romsdal", false },
                    { 1212, "16", 167, 16, "Sør-Trøndelag", false },
                    { 1213, "17", 167, 17, "Nord-Trøndelag", false },
                    { 1214, "18", 167, 18, "Nordland", false },
                    { 1215, "19", 167, 19, "Troms", false },
                    { 1216, "20", 167, 20, "Finnmark", false },
                    { 1217, "21", 167, 21, "Svalbard", false },
                    { 1218, "22", 167, 22, "Jan Mayen", false },
                    { 1219, "", 157, 1, "Province No. 1", false },
                    { 1220, "", 157, 2, "Province No. 2", false },
                    { 1221, "", 157, 3, "Province No. 3", false },
                    { 1222, "", 157, 4, "Gandaki Pradesh", false },
                    { 1223, "", 157, 5, "Province No. 5", false },
                    { 1224, "", 157, 6, "Karnali Pradesh", false },
                    { 1225, "", 157, 7, "Sudurpashchim Pradesh", false },
                    { 1226, "", 160, 0, "Northland", false },
                    { 1227, "", 160, 0, "Auckland", false },
                    { 1228, "", 160, 0, "Waikato", false },
                    { 1229, "", 160, 0, "Waitomo", false },
                    { 1230, "", 160, 0, "Bay of Plenty", false },
                    { 1231, "", 160, 0, "Taupo", false },
                    { 1232, "", 160, 0, "King Country", false },
                    { 1233, "", 160, 0, "Taranaki", false },
                    { 1234, "", 160, 0, "Wanganui", false },
                    { 1235, "", 160, 0, "Manawatu", false },
                    { 1236, "", 160, 0, "Horowhenua", false },
                    { 1237, "", 160, 0, "Kapiti", false },
                    { 1238, "", 160, 0, "Gisborne", false },
                    { 1239, "", 160, 0, "Hawkes Bay", false },
                    { 1240, "", 160, 0, "Wairarapa", false },
                    { 1241, "", 160, 0, "Wellington", false },
                    { 1242, "", 160, 0, "Nelson", false },
                    { 1243, "", 160, 0, "Marlborough", false },
                    { 1244, "", 160, 0, "Buller", false },
                    { 1245, "", 160, 0, "West Coast", false },
                    { 1246, "", 160, 0, "Canterbury", false },
                    { 1247, "", 160, 0, "Otago", false },
                    { 1248, "", 160, 0, "Southland", false },
                    { 1249, "", 176, 1, "Abra", false },
                    { 1250, "", 176, 2, "Agusan del Norte", false },
                    { 1251, "", 176, 3, "Agusan del Sur", false },
                    { 1252, "", 176, 4, "Aklan", false },
                    { 1253, "", 176, 5, "Albay", false },
                    { 1254, "", 176, 6, "Antique", false },
                    { 1255, "", 176, 7, "Apayao", false },
                    { 1256, "", 176, 8, "Aurora", false },
                    { 1257, "", 176, 9, "Basilan", false },
                    { 1258, "", 176, 10, "Bataan", false },
                    { 1259, "", 176, 11, "Batanes", false },
                    { 1260, "", 176, 12, "Batangas", false },
                    { 1261, "", 176, 13, "Benguet", false },
                    { 1262, "", 176, 14, "Biliran", false },
                    { 1263, "", 176, 15, "Bohol", false },
                    { 1264, "", 176, 16, "Bukidnon", false },
                    { 1265, "", 176, 17, "Bulacan", false },
                    { 1266, "", 176, 18, "Cagayan", false },
                    { 1267, "", 176, 19, "Camarines Norte", false },
                    { 1268, "", 176, 20, "Camarines Sur", false },
                    { 1269, "", 176, 21, "Camiguin", false },
                    { 1270, "", 176, 22, "Capiz", false },
                    { 1271, "", 176, 23, "Catanduanes", false },
                    { 1272, "", 176, 24, "Cavite", false },
                    { 1273, "", 176, 25, "Cebu", false },
                    { 1274, "", 176, 26, "Compostela Valley", false },
                    { 1275, "", 176, 27, "Cotabato", false },
                    { 1276, "", 176, 28, "Davao del Norte", false },
                    { 1277, "", 176, 29, "Davao del Sur", false },
                    { 1278, "", 176, 30, "Davao Occidental", false },
                    { 1279, "", 176, 31, "Davao Oriental", false },
                    { 1280, "", 176, 32, "Dinagat Islands", false },
                    { 1281, "", 176, 33, "Eastern Samar", false },
                    { 1282, "", 176, 34, "Guimaras", false },
                    { 1283, "", 176, 35, "Ifugao", false },
                    { 1284, "", 176, 36, "Ilocos Norte", false },
                    { 1285, "", 176, 37, "Ilocos Sur", false },
                    { 1286, "", 176, 38, "Iloilo", false },
                    { 1287, "", 176, 39, "Isabela", false },
                    { 1288, "", 176, 40, "Kalinga", false },
                    { 1289, "", 176, 41, "La Union", false },
                    { 1290, "", 176, 42, "Laguna", false },
                    { 1291, "", 176, 43, "Lanao del Norte", false },
                    { 1292, "", 176, 44, "Lanao del Sur", false },
                    { 1293, "", 176, 45, "Leyte", false },
                    { 1294, "", 176, 46, "Maguindanao", false },
                    { 1295, "", 176, 47, "Marinduque", false },
                    { 1296, "", 176, 48, "Masbate", false },
                    { 1297, "", 176, 49, "Misamis Occidental", false },
                    { 1298, "", 176, 50, "Misamis Oriental", false },
                    { 1299, "", 176, 51, "Mountain Province", false },
                    { 1300, "", 176, 52, "Negros Occidental", false },
                    { 1301, "", 176, 53, "Negros Oriental", false },
                    { 1302, "", 176, 54, "Northern Samar", false },
                    { 1303, "", 176, 55, "Nueva Ecija", false },
                    { 1304, "", 176, 56, "Nueva Vizcaya", false },
                    { 1305, "", 176, 57, "Occidental Mindoro", false },
                    { 1306, "", 176, 58, "Oriental Mindoro", false },
                    { 1307, "", 176, 59, "Palawan", false },
                    { 1308, "", 176, 60, "Pampanga", false },
                    { 1309, "", 176, 61, "Pangasinan", false },
                    { 1310, "", 176, 62, "Quezon", false },
                    { 1311, "", 176, 63, "Quirino", false },
                    { 1312, "", 176, 64, "Rizal", false },
                    { 1313, "", 176, 65, "Romblon", false },
                    { 1314, "", 176, 66, "Samar", false },
                    { 1315, "", 176, 67, "Sarangani", false },
                    { 1316, "", 176, 68, "Siquijor", false },
                    { 1317, "", 176, 69, "Sorsogon", false },
                    { 1318, "", 176, 70, "South Cotabato", false },
                    { 1319, "", 176, 71, "Southern Leyte", false },
                    { 1320, "", 176, 72, "Sultan Kudarat", false },
                    { 1321, "", 176, 73, "Sulu", false },
                    { 1322, "", 176, 74, "Surigao del Norte", false },
                    { 1323, "", 176, 75, "Surigao del Sur", false },
                    { 1324, "", 176, 76, "Tarlac", false },
                    { 1325, "", 176, 77, "Tawi-Tawi", false },
                    { 1326, "", 176, 78, "Zambales", false },
                    { 1327, "", 176, 79, "Zamboanga del Norte", false },
                    { 1328, "", 176, 80, "Zamboanga del Sur", false },
                    { 1329, "", 176, 81, "Zamboanga Sibugay", false },
                    { 1330, "", 176, 82, "Metro Manila", false },
                    { 1331, "", 169, 0, "Azad Kashmir", false },
                    { 1332, "", 169, 0, "Balochistan", false },
                    { 1333, "", 169, 0, "Capital Territory", false },
                    { 1334, "", 169, 0, "Gilgit–Baltistan", false },
                    { 1335, "", 169, 0, "Khyber Pakhtunkhwa", false },
                    { 1336, "", 169, 0, "Punjab", false },
                    { 1337, "", 169, 0, "Sindh", false },
                    { 1338, "", 169, 0, "Tribal Areas", false },
                    { 1339, "", 178, 0, "Dolnośląskie", false },
                    { 1340, "", 178, 0, "Kujawsko-pomorskie", false },
                    { 1341, "", 178, 0, "Lubelskie", false },
                    { 1342, "", 178, 0, "Lubuskie", false },
                    { 1343, "", 178, 0, "Łódzkie", false },
                    { 1344, "", 178, 0, "Małopolskie", false },
                    { 1345, "", 178, 0, "Mazowieckie", false },
                    { 1346, "", 178, 0, "Opolskie", false },
                    { 1347, "", 178, 0, "Podkarpackie", false },
                    { 1348, "", 178, 0, "Podlaskie", false },
                    { 1349, "", 178, 0, "Pomorskie", false },
                    { 1350, "", 178, 0, "Śląskie", false },
                    { 1351, "", 178, 0, "Świętokrzyskie", false },
                    { 1352, "", 178, 0, "Warmińsko-mazurskie", false },
                    { 1353, "", 178, 0, "Wielkopolskie", false },
                    { 1354, "", 178, 0, "Zachodniopomorskie", false },
                    { 1355, "01", 179, 1, "Aveiro", false },
                    { 1356, "02", 179, 2, "Beja", false },
                    { 1357, "03", 179, 3, "Braga", false },
                    { 1358, "04", 179, 4, "Bragança", false },
                    { 1359, "05", 179, 5, "Castelo Branco", false },
                    { 1360, "06", 179, 6, "Coimbra", false },
                    { 1361, "07", 179, 7, "Évora", false },
                    { 1362, "08", 179, 8, "Faro", false },
                    { 1363, "09", 179, 9, "Guarda", false },
                    { 1364, "10", 179, 10, "Leiria", false },
                    { 1365, "11", 179, 11, "Lisboa", false },
                    { 1366, "12", 179, 12, "Portalegre", false },
                    { 1367, "13", 179, 13, "Porto", false },
                    { 1368, "14", 179, 14, "Santarém", false },
                    { 1369, "15", 179, 15, "Setúbal", false },
                    { 1370, "16", 179, 16, "Viana do Castelo", false },
                    { 1371, "17", 179, 17, "Vila Real", false },
                    { 1372, "18", 179, 18, "Viseu", false },
                    { 1373, "20", 179, 19, "Região Autónoma dos Açores", false },
                    { 1374, "30", 179, 20, "Região Autónoma da Madeira", false },
                    { 1375, "AB", 183, 1, "Alba", false },
                    { 1376, "AR", 183, 2, "Arad", false },
                    { 1377, "AG", 183, 3, "Argeș", false },
                    { 1378, "BC", 183, 4, "Bacău", false },
                    { 1379, "BH", 183, 5, "Bihor", false },
                    { 1380, "BN", 183, 6, "Bistrița-Năsăud", false },
                    { 1381, "BT", 183, 7, "Botoșani", false },
                    { 1382, "BV", 183, 8, "Brașov", false },
                    { 1383, "BR", 183, 9, "Brăila", false },
                    { 1384, "B", 183, 10, "București Sector 1", false },
                    { 1385, "B", 183, 11, "București Sector 2", false },
                    { 1386, "B", 183, 12, "București Sector 3", false },
                    { 1387, "B", 183, 13, "București Sector 4", false },
                    { 1388, "B", 183, 14, "București Sector 5", false },
                    { 1389, "B", 183, 15, "București Sector 6", false },
                    { 1390, "BZ", 183, 16, "Buzău", false },
                    { 1391, "CS", 183, 17, "Caraș-Severin", false },
                    { 1392, "CL", 183, 18, "Călărași", false },
                    { 1393, "CJ", 183, 19, "Cluj", false },
                    { 1394, "CT", 183, 20, "Constanța", false },
                    { 1395, "CV", 183, 21, "Covasna", false },
                    { 1396, "DB", 183, 22, "Dâmbovița", false },
                    { 1397, "DJ", 183, 23, "Dolj", false },
                    { 1398, "GL", 183, 24, "Galați", false },
                    { 1399, "GR", 183, 25, "Giurgiu", false },
                    { 1400, "GJ", 183, 26, "Gorj", false },
                    { 1401, "HR", 183, 27, "Harghita", false },
                    { 1402, "HD", 183, 28, "Hunedoara", false },
                    { 1403, "IL", 183, 29, "Ialomița", false },
                    { 1404, "IS", 183, 30, "Iași", false },
                    { 1405, "IF", 183, 31, "Ilfov", false },
                    { 1406, "MM", 183, 32, "Maramureș", false },
                    { 1407, "MH", 183, 33, "Mehedinți", false },
                    { 1408, "MS", 183, 34, "Mureș", false },
                    { 1409, "NT", 183, 35, "Neamț", false },
                    { 1410, "OT", 183, 36, "Olt", false },
                    { 1411, "PH", 183, 37, "Prahova", false },
                    { 1412, "SM", 183, 38, "Satu Mare", false },
                    { 1413, "SJ", 183, 39, "Sălaj", false },
                    { 1414, "SB", 183, 40, "Sibiu", false },
                    { 1415, "SV", 183, 41, "Suceava", false },
                    { 1416, "TR", 183, 42, "Teleorman", false },
                    { 1417, "TM", 183, 43, "Timiș", false },
                    { 1418, "TL", 183, 44, "Tulcea", false },
                    { 1419, "VS", 183, 45, "Vaslui", false },
                    { 1420, "VL", 183, 46, "Vâlcea", false },
                    { 1421, "VN", 183, 47, "Vrancea", false },
                    { 1422, "", 198, 0, "Serbia", false },
                    { 1423, "", 198, 0, "Kosovo", false },
                    { 1424, "", 198, 0, "Vojvodina", false },
                    { 1425, "01", 184, 1, "Адыгея", false },
                    { 1426, "04", 184, 1, "Алтай", false },
                    { 1427, "22", 184, 1, "Алтайский край", false },
                    { 1428, "28", 184, 1, "Амурская область", false },
                    { 1429, "29", 184, 1, "Архангельская область", false },
                    { 1430, "30", 184, 1, "Астраханская область", false },
                    { 1431, "02", 184, 1, "Башкортостан", false },
                    { 1432, "31", 184, 1, "Белгородская область", false },
                    { 1433, "32", 184, 1, "Брянская область", false },
                    { 1434, "03", 184, 1, "Бурятия", false },
                    { 1435, "33", 184, 1, "Владимирская область", false },
                    { 1436, "34", 184, 1, "Волгоградская область", false },
                    { 1437, "35", 184, 1, "Вологодская область", false },
                    { 1438, "36", 184, 1, "Воронежская область", false },
                    { 1439, "05", 184, 1, "Дагестан", false },
                    { 1440, "79", 184, 1, "Еврейская автономная область", false },
                    { 1441, "75", 184, 1, "Забайкальский край", false },
                    { 1442, "37", 184, 1, "Ивановская область", false },
                    { 1443, "06", 184, 1, "Ингушетия", false },
                    { 1444, "38", 184, 1, "Иркутская область", false },
                    { 1445, "7", 184, 1, "Кабардино-Балкарская Республика", false },
                    { 1446, "39", 184, 1, "Калининградская область", false },
                    { 1447, "08", 184, 1, "Калмыкия", false },
                    { 1448, "40", 184, 1, "Калужская область", false },
                    { 1449, "41", 184, 1, "Камчатский край", false },
                    { 1450, "09", 184, 1, "Карачаево-Черкесская Республика", false },
                    { 1451, "10", 184, 1, "Карелия", false },
                    { 1452, "42", 184, 1, "Кемеровская область", false },
                    { 1453, "43", 184, 1, "Кировская область", false },
                    { 1454, "11", 184, 1, "Коми", false },
                    { 1455, "44", 184, 1, "Костромская область", false },
                    { 1456, "23", 184, 1, "Краснодарский край", false },
                    { 1457, "24", 184, 1, "Красноярский край", false },
                    { 1458, "45", 184, 1, "Курганская область", false },
                    { 1459, "46", 184, 1, "Курская область", false },
                    { 1460, "47", 184, 1, "Ленинградская область", false },
                    { 1461, "48", 184, 1, "Липецкая область", false },
                    { 1462, "49", 184, 1, "Магаданская область", false },
                    { 1463, "12", 184, 1, "Марий Эл", false },
                    { 1464, "13", 184, 1, "Мордовия", false },
                    { 1465, "77", 184, 1, "Москва", false },
                    { 1466, "50", 184, 1, "Московская область", false },
                    { 1467, "51", 184, 1, "Мурманская область", false },
                    { 1468, "83", 184, 1, "Ненецкий автономный округ", false },
                    { 1469, "52", 184, 1, "Нижегородская область", false },
                    { 1470, "53", 184, 1, "Новгородская область", false },
                    { 1471, "54", 184, 1, "Новосибирская область", false },
                    { 1472, "55", 184, 1, "Омская область", false },
                    { 1473, "56", 184, 1, "Оренбургская область", false },
                    { 1474, "57", 184, 1, "Орловская область", false },
                    { 1475, "58", 184, 1, "Пензенская область", false },
                    { 1476, "59", 184, 1, "Пермский край", false },
                    { 1477, "25", 184, 1, "Приморский край", false },
                    { 1478, "60", 184, 1, "Псковская область", false },
                    { 1479, "61", 184, 1, "Ростовская область", false },
                    { 1480, "62", 184, 1, "Рязанская область", false },
                    { 1481, "63", 184, 1, "Самарская область", false },
                    { 1482, "78", 184, 1, "Санкт-Петербург", false },
                    { 1483, "64", 184, 1, "Саратовская область", false },
                    { 1484, "14", 184, 1, "Саха (Якутия)", false },
                    { 1485, "65", 184, 1, "Сахалинская область", false },
                    { 1486, "66", 184, 1, "Свердловская область", false },
                    { 1487, "92", 184, 1, "Севастополь", false },
                    { 1488, "15", 184, 1, "Северная Осетия-Алания", false },
                    { 1489, "67", 184, 1, "Смоленская область", false },
                    { 1490, "26", 184, 1, "Ставропольский край", false },
                    { 1491, "68", 184, 1, "Тамбовская область", false },
                    { 1492, "16", 184, 1, "Татарстан", false },
                    { 1493, "69", 184, 1, "Тверская область", false },
                    { 1494, "70", 184, 1, "Томская область", false },
                    { 1495, "71", 184, 1, "Тульская область", false },
                    { 1496, "17", 184, 1, "Тыва", false },
                    { 1497, "72", 184, 1, "Тюменская область", false },
                    { 1498, "18", 184, 1, "Удмуртская Республика", false },
                    { 1499, "73", 184, 1, "Ульяновская область", false },
                    { 1500, "27", 184, 1, "Хабаровский край", false },
                    { 1501, "19", 184, 1, "Хакасия", false },
                    { 1502, "86", 184, 1, "Ханты-Мансийский автономный округ-Югра", false },
                    { 1503, "74", 184, 1, "Челябинская область", false },
                    { 1504, "95", 184, 1, "Чеченская Республика", false },
                    { 1505, "21", 184, 1, "Чувашская Республика", false },
                    { 1506, "87", 184, 1, "Чукотский автономный округ", false },
                    { 1507, "89", 184, 1, "Ямало-Ненецкий автономный округ", false },
                    { 1508, "76", 184, 1, "Ярославская область", false },
                    { 1509, "", 196, 0, "Eastern Cape", false },
                    { 1510, "", 196, 1, "Al Bahah", false },
                    { 1511, "", 196, 2, "Al Jawf", false },
                    { 1512, "", 196, 3, "Al Madinah", false },
                    { 1513, "", 196, 4, "Al Qasim", false },
                    { 1514, "", 196, 5, "Al Riyadh", false },
                    { 1515, "", 196, 6, "Asir", false },
                    { 1516, "", 196, 7, "Eastern Province", false },
                    { 1517, "", 196, 8, "Ha'il", false },
                    { 1518, "", 196, 9, "Jizan", false },
                    { 1519, "", 196, 10, "Makkah", false },
                    { 1520, "", 196, 11, "Najran", false },
                    { 1521, "", 196, 12, "Northern Borders", false },
                    { 1522, "", 196, 13, "Tabuk", false },
                    { 1523, "01", 215, 1, "Stockholms län", false },
                    { 1524, "03", 215, 3, "Uppsala län", false },
                    { 1525, "04", 215, 4, "Södermanlands län", false },
                    { 1526, "05", 215, 5, "Östergötlands län", false },
                    { 1527, "06", 215, 6, "Jönköpings län", false },
                    { 1528, "07", 215, 7, "Kronobergs län", false },
                    { 1529, "08", 215, 8, "Kalmar län", false },
                    { 1530, "09", 215, 9, "Gotlands län", false },
                    { 1531, "11", 215, 11, "Blekinge län", false },
                    { 1532, "12", 215, 12, "Skåne län", false },
                    { 1533, "14", 215, 14, "Hallands län", false },
                    { 1534, "15", 215, 15, "Västra Götalands län", false },
                    { 1535, "17", 215, 17, "Värmlands län", false },
                    { 1536, "18", 215, 18, "Örebro län", false },
                    { 1537, "19", 215, 19, "Västmanlands län", false },
                    { 1538, "20", 215, 20, "Dalarnas län", false },
                    { 1539, "21", 215, 21, "Gävleborgs län", false },
                    { 1540, "22", 215, 22, "Jämtlands län", false },
                    { 1541, "23", 215, 23, "Västernorrlands län", false },
                    { 1542, "24", 215, 24, "Västerbottens län", false },
                    { 1543, "25", 215, 25, "Norbottens län", false },
                    { 1544, "", 204, 0, "Pomurska", false },
                    { 1545, "", 204, 0, "Podravska", false },
                    { 1546, "", 204, 0, "Koroška", false },
                    { 1547, "", 204, 0, "Savinjska", false },
                    { 1548, "", 204, 0, "Zasavska", false },
                    { 1549, "", 204, 0, "Posavska", false },
                    { 1550, "", 204, 0, "Jugovzhodna Slovenija", false },
                    { 1551, "", 204, 0, "Primorsko-notranjska", false },
                    { 1552, "", 204, 0, "Osrednjeslovenska", false },
                    { 1553, "", 204, 0, "Gorenjska", false },
                    { 1554, "", 204, 0, "Goriška", false },
                    { 1555, "", 204, 0, "Obalno-kraška", false },
                    { 1556, "", 203, 0, "Bratislavský kraj", false },
                    { 1557, "", 203, 0, "Trnavský kraj", false },
                    { 1558, "", 203, 0, "Nitrianský kraj", false },
                    { 1559, "", 203, 0, "Trenčianský kraj", false },
                    { 1560, "", 203, 0, "Žilinský kraj", false },
                    { 1561, "", 203, 0, "Banskobystrický kraj", false },
                    { 1562, "", 203, 0, "Košický kraj", false },
                    { 1563, "", 203, 0, "Prešovský kraj", false },
                    { 1564, "", 228, 0, "Adana", false },
                    { 1565, "", 228, 0, "Adıyaman", false },
                    { 1566, "", 228, 0, "Afyonkarahisar", false },
                    { 1567, "", 228, 0, "Ağrı", false },
                    { 1568, "", 228, 0, "Aksaray", false },
                    { 1569, "", 228, 0, "Amasya", false },
                    { 1570, "", 228, 0, "Ankara", false },
                    { 1571, "", 228, 0, "Antalya", false },
                    { 1572, "", 228, 0, "Ardahan", false },
                    { 1573, "", 228, 0, "Artvin", false },
                    { 1574, "", 228, 0, "Aydın", false },
                    { 1575, "", 228, 0, "Balıkesir", false },
                    { 1576, "", 228, 0, "Bartın", false },
                    { 1577, "", 228, 0, "Batman", false },
                    { 1578, "", 228, 0, "Bayburt", false },
                    { 1579, "", 228, 0, "Bilecik", false },
                    { 1580, "", 228, 0, "Bingöl", false },
                    { 1581, "", 228, 0, "Bitlis", false },
                    { 1582, "", 228, 0, "Bolu", false },
                    { 1583, "", 228, 0, "Burdur", false },
                    { 1584, "", 228, 0, "Bursa", false },
                    { 1585, "", 228, 0, "Çanakkale", false },
                    { 1586, "", 228, 0, "Çankırı", false },
                    { 1587, "", 228, 0, "Çorum", false },
                    { 1588, "", 228, 0, "Denizli", false },
                    { 1589, "", 228, 0, "Diyarbakır", false },
                    { 1590, "", 228, 0, "Düzce", false },
                    { 1591, "", 228, 0, "Edirne", false },
                    { 1592, "", 228, 0, "Elazığ", false },
                    { 1593, "", 228, 0, "Erzincan", false },
                    { 1594, "", 228, 0, "Erzurum", false },
                    { 1595, "", 228, 0, "Eskişehir", false },
                    { 1596, "", 228, 0, "Gaziantep", false },
                    { 1597, "", 228, 0, "Giresun", false },
                    { 1598, "", 228, 0, "Gümüşhane", false },
                    { 1599, "", 228, 0, "Hakkari", false },
                    { 1600, "", 228, 0, "Hatay", false },
                    { 1601, "", 228, 0, "Iğdır", false },
                    { 1602, "", 228, 0, "Isparta", false },
                    { 1603, "", 228, 0, "İstanbul", false },
                    { 1604, "", 228, 0, "İzmir", false },
                    { 1605, "", 228, 0, "Kahramanmaraş", false },
                    { 1606, "", 228, 0, "Karabük", false },
                    { 1607, "", 228, 0, "Karaman", false },
                    { 1608, "", 228, 0, "Kars", false },
                    { 1609, "", 228, 0, "Kastamonu", false },
                    { 1610, "", 228, 0, "Kayseri", false },
                    { 1611, "", 228, 0, "Kırıkkale", false },
                    { 1612, "", 228, 0, "Kırklareli", false },
                    { 1613, "", 228, 0, "Kırşehir", false },
                    { 1614, "", 228, 0, "Kilis", false },
                    { 1615, "", 228, 0, "Kocaeli", false },
                    { 1616, "", 228, 0, "Konya", false },
                    { 1617, "", 228, 0, "Kütahya", false },
                    { 1618, "", 228, 0, "Malatya", false },
                    { 1619, "", 228, 0, "Manisa", false },
                    { 1620, "", 228, 0, "Mardin", false },
                    { 1621, "", 228, 0, "Mersin", false },
                    { 1622, "", 228, 0, "Muğla", false },
                    { 1623, "", 228, 0, "Muş", false },
                    { 1624, "", 228, 0, "Nevşehir", false },
                    { 1625, "", 228, 0, "Niğde", false },
                    { 1626, "", 228, 0, "Ordu", false },
                    { 1627, "", 228, 0, "Osmaniye", false },
                    { 1628, "", 228, 0, "Rize", false },
                    { 1629, "", 228, 0, "Sakarya", false },
                    { 1630, "", 228, 0, "Samsun", false },
                    { 1631, "", 228, 0, "Siirt", false },
                    { 1632, "", 228, 0, "Sinop", false },
                    { 1633, "", 228, 0, "Sivas", false },
                    { 1634, "", 228, 0, "Şanlıurfa", false },
                    { 1635, "", 228, 0, "Şırnak", false },
                    { 1636, "", 228, 0, "Tekirdağ", false },
                    { 1637, "", 228, 0, "Tokat", false },
                    { 1638, "", 228, 0, "Trabzon", false },
                    { 1639, "", 228, 0, "Tunceli", false },
                    { 1640, "", 228, 0, "Uşak", false },
                    { 1641, "", 228, 0, "Van", false },
                    { 1642, "", 228, 0, "Yalova", false },
                    { 1643, "", 228, 0, "Yozgat", false },
                    { 1644, "", 228, 0, "Zonguldak", false },
                    { 1645, "Вінн. обл.", 233, 2, "Вінницька область", false },
                    { 1646, "Волин. обл.", 233, 3, "Волинська область", false },
                    { 1647, "Дніпроп. обл.", 233, 4, "Дніпропетровська область", false },
                    { 1648, "Донец. обл.", 233, 5, "Донецька область", false },
                    { 1649, "Житом. обл.", 233, 6, "Житомирська область", false },
                    { 1650, "Закарп. обл.", 233, 7, "Закарпатська область", false },
                    { 1651, "Запоріз. обл.", 233, 8, "Запорізька область", false },
                    { 1652, "Івано-Фр. обл.", 233, 9, "Івано-Франківська область", false },
                    { 1653, "Київ. обл.", 233, 10, "Київська область", false },
                    { 1654, "Кіровогр. обл.", 233, 11, "Кіровоградська область", false },
                    { 1655, "Луган. обл.", 233, 12, "Луганська область", false },
                    { 1656, "Львів. обл.", 233, 13, "Львівська область", false },
                    { 1657, "Микол. обл.", 233, 14, "Миколаївська область", false },
                    { 1658, "Одес. обл.", 233, 15, "Одеська область", false },
                    { 1659, "Полтав. обл.", 233, 16, "Полтавська область", false },
                    { 1660, "Рівн. обл.", 233, 17, "Рівненська область", false },
                    { 1661, "Сумськ. обл.", 233, 18, "Сумська область", false },
                    { 1662, "Терноп. обл.", 233, 19, "Тернопільська область", false },
                    { 1663, "Харк. обл.", 233, 20, "Харківська область", false },
                    { 1664, "Херсон. обл.", 233, 20, "Херсонська область", false },
                    { 1665, "Хмельн. обл.", 233, 21, "Хмельницька область", false },
                    { 1666, "Черкас. обл.", 233, 22, "Черкаська область", false },
                    { 1667, "Чернів. обл.", 233, 23, "Чернівецька область", false },
                    { 1668, "Черніг. обл.", 233, 24, "Чернігівська область", false },
                    { 1669, "AA", 237, 1, "AA (Armed Forces Americas)", false },
                    { 1670, "AE", 237, 1, "AE (Armed Forces Europe)", false },
                    { 1671, "AL", 237, 1, "Alabama", false },
                    { 1672, "AK", 237, 1, "Alaska", false },
                    { 1673, "AS", 237, 1, "American Samoa", false },
                    { 1674, "AP", 237, 1, "AP (Armed Forces Pacific)", false },
                    { 1675, "AZ", 237, 1, "Arizona", false },
                    { 1676, "AR", 237, 1, "Arkansas", false },
                    { 1677, "CA", 237, 1, "California", false },
                    { 1678, "CO", 237, 1, "Colorado", false },
                    { 1679, "CT", 237, 1, "Connecticut", false },
                    { 1680, "DE", 237, 1, "Delaware", false },
                    { 1681, "DC", 237, 1, "District of Columbia", false },
                    { 1682, "FM", 237, 1, "Federated States of Micronesia", false },
                    { 1683, "FL", 237, 1, "Florida", false },
                    { 1684, "GA", 237, 1, "Georgia", false },
                    { 1685, "GU", 237, 1, "Guam", false },
                    { 1686, "HI", 237, 1, "Hawaii", false },
                    { 1687, "ID", 237, 1, "Idaho", false },
                    { 1688, "IL", 237, 1, "Illinois", false },
                    { 1689, "IN", 237, 1, "Indiana", false },
                    { 1690, "IA", 237, 1, "Iowa", false },
                    { 1691, "KS", 237, 1, "Kansas", false },
                    { 1692, "KY", 237, 1, "Kentucky", false },
                    { 1693, "LA", 237, 1, "Louisiana", false },
                    { 1694, "ME", 237, 1, "Maine", false },
                    { 1695, "MH", 237, 1, "Marshall Islands", false },
                    { 1696, "MD", 237, 1, "Maryland", false },
                    { 1697, "MA", 237, 1, "Massachusetts", false },
                    { 1698, "MI", 237, 1, "Michigan", false },
                    { 1699, "MN", 237, 1, "Minnesota", false },
                    { 1700, "MS", 237, 1, "Mississippi", false },
                    { 1701, "MO", 237, 1, "Missouri", false },
                    { 1702, "MT", 237, 1, "Montana", false },
                    { 1703, "NE", 237, 1, "Nebraska", false },
                    { 1704, "NV", 237, 1, "Nevada", false },
                    { 1705, "NH", 237, 1, "New Hampshire", false },
                    { 1706, "NJ", 237, 1, "New Jersey", false },
                    { 1707, "NM", 237, 1, "New Mexico", false },
                    { 1708, "NY", 237, 1, "New York", false },
                    { 1709, "NC", 237, 1, "North Carolina", false },
                    { 1710, "ND", 237, 1, "North Dakota", false },
                    { 1711, "MP", 237, 1, "Northern Mariana Islands", false },
                    { 1712, "OH", 237, 1, "Ohio", false },
                    { 1713, "OK", 237, 1, "Oklahoma", false },
                    { 1714, "OR", 237, 1, "Oregon", false },
                    { 1715, "PW", 237, 1, "Palau", false },
                    { 1716, "PA", 237, 1, "Pennsylvania", false },
                    { 1717, "PR", 237, 1, "Puerto Rico", false },
                    { 1718, "RI", 237, 1, "Rhode Island", false },
                    { 1719, "SC", 237, 1, "South Carolina", false },
                    { 1720, "SD", 237, 1, "South Dakota", false },
                    { 1721, "TN", 237, 1, "Tennessee", false },
                    { 1722, "TX", 237, 1, "Texas", false },
                    { 1723, "UT", 237, 1, "Utah", false },
                    { 1724, "VT", 237, 1, "Vermont", false },
                    { 1725, "VI", 237, 1, "Virgin Islands", false },
                    { 1726, "VA", 237, 1, "Virginia", false },
                    { 1727, "WA", 237, 1, "Washington", false },
                    { 1728, "WV", 237, 1, "West Virginia", false },
                    { 1729, "WI", 237, 1, "Wisconsin", false },
                    { 1730, "WY", 237, 1, "Wyoming", false },
                    { 1731, "", 241, 1, "Amazonas", false },
                    { 1732, "", 241, 2, "Anzoategui", false },
                    { 1733, "", 241, 3, "Apure", false },
                    { 1734, "", 241, 4, "Aragua", false },
                    { 1735, "", 241, 5, "Barinas", false },
                    { 1736, "", 241, 6, "Bolívar", false },
                    { 1737, "", 241, 7, "Carabobo", false },
                    { 1738, "", 241, 8, "Cojedes", false },
                    { 1739, "", 241, 9, "Delta Amacuro", false },
                    { 1740, "", 241, 10, "Distrito Capital", false },
                    { 1741, "", 241, 11, "Falcón", false },
                    { 1742, "", 241, 12, "Guárico", false },
                    { 1743, "", 241, 13, "Lara", false },
                    { 1744, "", 241, 14, "Mérida", false },
                    { 1745, "", 241, 15, "Miranda", false },
                    { 1746, "", 241, 16, "Monagas", false },
                    { 1747, "", 241, 17, "Nueva Esparta", false },
                    { 1748, "", 241, 18, "Portuguesa", false },
                    { 1749, "", 241, 19, "Sucre", false },
                    { 1750, "", 241, 20, "Táchira", false },
                    { 1751, "", 241, 21, "Trujillo", false },
                    { 1752, "", 241, 22, "Vargas", false },
                    { 1753, "", 241, 23, "Yaracuy", false },
                    { 1754, "", 241, 24, "Zulia", false },
                    { 1755, "HN", 242, 1, "Hà Nội", false },
                    { 1756, "HCM", 242, 2, "Hồ Chí Minh", false },
                    { 1757, "ĐN", 242, 3, "Đà Nẵng", false },
                    { 1758, "HP", 242, 4, "Hải Phòng", false },
                    { 1759, "CT", 242, 5, "Cần Thơ", false },
                    { 1760, "HG", 242, 6, "Hà Giang", false },
                    { 1761, "CB", 242, 6, "Cao Bằng", false },
                    { 1762, "BK", 242, 6, "Bắc Kạn", false },
                    { 1763, "TQ", 242, 6, "Tuyên Quang", false },
                    { 1764, "LC", 242, 6, "Lào Cai", false },
                    { 1765, "ĐB", 242, 6, "Điện Biên", false },
                    { 1766, "LC", 242, 6, "Lai Châu", false },
                    { 1767, "SL", 242, 6, "Sơn La", false },
                    { 1768, "YB", 242, 6, "Yên Bái", false },
                    { 1769, "HB", 242, 6, "Hòa Bình", false },
                    { 1770, "TN", 242, 6, "Thái Nguyên", false },
                    { 1771, "LS", 242, 6, "Lạng Sơn", false },
                    { 1772, "QN", 242, 6, "Quảng Ninh", false },
                    { 1773, "BG", 242, 6, "Bắc Giang", false },
                    { 1774, "PT", 242, 6, "Phú Thọ", false },
                    { 1775, "VP", 242, 6, "Vĩnh Phúc", false },
                    { 1776, "BN", 242, 6, "Bắc Ninh", false },
                    { 1777, "HD", 242, 6, "Hải Dương", false },
                    { 1778, "HY", 242, 6, "Hưng Yên", false },
                    { 1779, "TB", 242, 6, "Thái Bình", false },
                    { 1780, "HN", 242, 6, "Hà Nam", false },
                    { 1781, "NĐ", 242, 6, "Nam Định", false },
                    { 1782, "NB", 242, 6, "Ninh Bình", false },
                    { 1783, "TH", 242, 6, "Thanh Hóa", false },
                    { 1784, "NA", 242, 6, "Nghệ An", false },
                    { 1785, "HT", 242, 6, "Hà Tĩnh", false },
                    { 1786, "QB", 242, 6, "Quảng Bình", false },
                    { 1787, "QT", 242, 6, "Quảng Trị", false },
                    { 1788, "TTH", 242, 6, "Thừa Thiên Huế", false },
                    { 1789, "QN", 242, 6, "Quảng Nam", false },
                    { 1790, "QN", 242, 6, "Quảng Ngãi", false },
                    { 1791, "BĐ", 242, 6, "Bình Định", false },
                    { 1792, "PY", 242, 6, "Phú Yên", false },
                    { 1793, "KH", 242, 6, "Khánh Hòa", false },
                    { 1794, "NT", 242, 6, "Ninh Thuận", false },
                    { 1795, "BT", 242, 6, "Bình Thuận", false },
                    { 1796, "KT", 242, 6, "Kon Tum", false },
                    { 1797, "GL", 242, 6, "Gia Lai", false },
                    { 1798, "ĐL", 242, 6, "Đắk Lắk", false },
                    { 1799, "ĐN", 242, 6, "Đắk Nông", false },
                    { 1800, "LĐ", 242, 6, "Lâm Đồng", false },
                    { 1801, "BP", 242, 6, "Bình Phước", false },
                    { 1802, "TN", 242, 6, "Tây Ninh", false },
                    { 1803, "BD", 242, 6, "Bình Dương", false },
                    { 1804, "ĐN", 242, 6, "Đồng Nai", false },
                    { 1805, "BR", 242, 6, "Bà Rịa - Vũng Tàu", false },
                    { 1806, "LA", 242, 6, "Long An", false },
                    { 1807, "TG", 242, 6, "Tiền Giang", false },
                    { 1808, "BT", 242, 6, "Bến Tre", false },
                    { 1809, "TV", 242, 6, "Trà Vinh", false },
                    { 1810, "VL", 242, 6, "Vĩnh Long", false },
                    { 1811, "ĐT", 242, 6, "Đồng Tháp", false },
                    { 1812, "AG", 242, 6, "An Giang", false },
                    { 1813, "KG", 242, 6, "Kiên Giang", false },
                    { 1814, "HG", 242, 6, "Hậu Giang", false },
                    { 1815, "ST", 242, 6, "Sóc Trăng", false },
                    { 1816, "BL", 242, 6, "Bạc Liêu", false },
                    { 1817, "CM", 242, 6, "Cà Mau", false },
                    { 1818, "EC", 207, 0, "Eastern Cape", false },
                    { 1819, "FS", 207, 0, "Free State", false },
                    { 1820, "GP", 207, 0, "Gauteng", false },
                    { 1821, "KZN", 207, 0, "KwaZulu-Natal", false },
                    { 1822, "LP", 207, 0, "Limpopo", false },
                    { 1823, "MP", 207, 0, "Mpumalanga", false },
                    { 1824, "NC", 207, 0, "Northern Cape", false },
                    { 1825, "NW", 207, 0, "North West", false },
                    { 1826, "WC", 207, 0, "Western Cape", false },
                    { 1827, "BU", 249, 0, "Bulawayo", false },
                    { 1828, "HA", 249, 0, "Harare", false },
                    { 1829, "MA", 249, 0, "Manicaland", false },
                    { 1830, "MC", 249, 0, "Mashonaland Central", false },
                    { 1831, "ME", 249, 0, "Mashonaland East", false },
                    { 1832, "MW", 249, 0, "Mashonaland West", false },
                    { 1833, "MV", 249, 0, "Masvingo", false },
                    { 1834, "MN", 249, 0, "Matabeleland North", false },
                    { 1835, "MS", 249, 0, "Matabeleland South", false },
                    { 1836, "MI", 249, 0, "Midlands", false },
                    { 1837, "ALZ", 100, 1, "البرز", true },
                    { 1838, "ARD", 100, 2, "اردبیل", true },
                    { 1839, "BUS", 100, 3, "بوشهر", true },
                    { 1840, "CBA", 100, 4, "چهارمحال و بختیاری", true },
                    { 1841, "EAZ", 100, 5, "آذربایجان شرقی", true },
                    { 1842, "FAR", 100, 6, "فارس", true },
                    { 1843, "GIL", 100, 7, "گیلان", true },
                    { 1844, "GOL", 100, 8, "گلستان", true },
                    { 1845, "HAM", 100, 9, "همدان", true },
                    { 1846, "HOR", 100, 10, "هرمزگان", true },
                    { 1847, "ILM", 100, 11, "ایلام", true },
                    { 1848, "ISF", 100, 12, "اصفهان", true },
                    { 1849, "KER", 100, 13, "کرمان", true },
                    { 1850, "KRM", 100, 14, "کرمانشاه", true },
                    { 1851, "KHU", 100, 15, "خوزستان", true },
                    { 1852, "KBA", 100, 16, "کهگیلویه و بویراحمد", true },
                    { 1853, "KUR", 100, 17, "کردستان", true },
                    { 1854, "LOR", 100, 18, "لرستان", true },
                    { 1855, "MAR", 100, 19, "مرکزی", true },
                    { 1856, "MAZ", 100, 20, "مازندران", true },
                    { 1857, "NKH", 100, 21, "خراسان شمالی", true },
                    { 1858, "QAZ", 100, 22, "قزوین", true },
                    { 1859, "QOM", 100, 23, "قم", true },
                    { 1860, "RKH", 100, 24, "خراسان رضوی", true },
                    { 1861, "SEM", 100, 25, "سمنان", true },
                    { 1862, "SBA", 100, 26, "سیستان و بلوچستان", true },
                    { 1863, "SKH", 100, 27, "خراسان جنوبی", true },
                    { 1864, "TEH", 100, 28, "تهران", true },
                    { 1865, "WAZ", 100, 29, "آذربایجان غربی", true },
                    { 1866, "YAZ", 100, 30, "یزد", true },
                    { 1867, "ZAN", 100, 31, "زنجان", true }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "TaxRate",
                columns: new[] { "id", "country_id", "percentage", "tax_category_id" },
                values: new object[,]
                {
                    { 1, 100, 0m, 1 },
                    { 2, 100, 2m, 2 },
                    { 3, 100, 5m, 5 },
                    { 4, 100, 9m, 9 },
                    { 5, 100, 20m, 20 }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "ProductBundle",
                columns: new[] { "id", "bundle_id", "display_order", "product_id" },
                values: new object[,]
                {
                    { 1, 1, 1, 1001 },
                    { 2, 1, 2, 1002 },
                    { 3, 2, 1, 1002 },
                    { 4, 2, 2, 1003 },
                    { 5, 3, 1, 1000 },
                    { 6, 3, 2, 1003 }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "ProductVariant",
                columns: new[] { "id", "old_sell_price", "product_id", "sku", "sell_price" },
                values: new object[,]
                {
                    { 2000, 0m, 1000, "CLOTH-1000-DF", 129.99m },
                    { 2001, 399.99m, 1001, "CLOTH-1001-DF", 299.99m },
                    { 2002, 119.99m, 1002, "CLOTH-1002-DF", 79.99m },
                    { 2003, 189.99m, 1003, "CLOTH-1003-DF", 149.99m }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "ProductInventory",
                columns: new[] { "id", "created_datetime", "reserved_quantity", "stock_quantity", "variant_id" },
                values: new object[,]
                {
                    { 3000, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), 0m, 45m, 2000 },
                    { 3001, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), 0m, 32m, 2001 },
                    { 3002, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), 0m, 78m, 2002 },
                    { 3003, new DateTime(2026, 4, 23, 0, 0, 0, 0, DateTimeKind.Utc), 0m, 23m, 2003 }
                });

            migrationBuilder.InsertData(
                schema: "Sale",
                table: "ProductVariantAttribute",
                columns: new[] { "id", "attribute_id", "variant_id" },
                values: new object[,]
                {
                    { 4000, 2, 2000 },
                    { 4001, 13, 2000 },
                    { 4002, 8, 2001 },
                    { 4003, 12, 2001 },
                    { 4004, 4, 2002 },
                    { 4005, 13, 2002 },
                    { 4006, 5, 2003 },
                    { 4007, 14, 2003 }
                });

            migrationBuilder.CreateIndex(
                name: "ix_abandoned_cart_reminder_last_sent_on_utc",
                schema: "Sale",
                table: "AbandonedCartReminder",
                column: "last_sent_on_utc");

            migrationBuilder.CreateIndex(
                name: "ix_abandoned_cart_reminder_user_id",
                schema: "Sale",
                table: "AbandonedCartReminder",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_address_country_id",
                schema: "Sale",
                table: "Address",
                column: "country_id");

            migrationBuilder.CreateIndex(
                name: "ix_address_state_province_id",
                schema: "Sale",
                table: "Address",
                column: "state_province_id");

            migrationBuilder.CreateIndex(
                name: "ix_address_user_id",
                schema: "Sale",
                table: "Address",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_article_editor_id",
                schema: "Cms",
                table: "Article",
                column: "editor_id");

            migrationBuilder.CreateIndex(
                name: "ix_article_preview_image_id",
                schema: "Cms",
                table: "Article",
                column: "preview_image_id");

            migrationBuilder.CreateIndex(
                name: "ix_article_writer_id",
                schema: "Cms",
                table: "Article",
                column: "writer_id");

            migrationBuilder.CreateIndex(
                name: "ix_article_tag_article_id",
                schema: "Cms",
                table: "ArticleTag",
                column: "article_id");

            migrationBuilder.CreateIndex(
                name: "ix_article_topic_article_id",
                schema: "Cms",
                table: "ArticleTopic",
                column: "article_id");

            migrationBuilder.CreateIndex(
                name: "ix_bundle_display_order",
                schema: "Sale",
                table: "Bundle",
                column: "display_order");

            migrationBuilder.CreateIndex(
                name: "ix_bundle_name",
                schema: "Sale",
                table: "Bundle",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_category_display_order",
                schema: "Sale",
                table: "Category",
                column: "display_order");

            migrationBuilder.CreateIndex(
                name: "ix_category_image_preview_id",
                schema: "Sale",
                table: "Category",
                column: "image_preview_id");

            migrationBuilder.CreateIndex(
                name: "ix_category_parent_category_id",
                schema: "Sale",
                table: "Category",
                column: "parent_category_id");

            migrationBuilder.CreateIndex(
                name: "ix_country_display_order",
                schema: "Sale",
                table: "Country",
                column: "display_order");

            migrationBuilder.CreateIndex(
                name: "ix_credit_top_up_payment_id",
                schema: "Sale",
                table: "CreditTopUp",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_top_up_payment_status_id",
                schema: "Sale",
                table: "CreditTopUp",
                column: "payment_status_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_top_up_user_id",
                schema: "Sale",
                table: "CreditTopUp",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_withdrawal_request_created_on_utc",
                schema: "Sale",
                table: "CreditWithdrawalRequest",
                column: "created_on_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_credit_withdrawal_request_processed_by_user_id",
                schema: "Sale",
                table: "CreditWithdrawalRequest",
                column: "processed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_withdrawal_request_status",
                schema: "Sale",
                table: "CreditWithdrawalRequest",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_credit_withdrawal_request_user_id",
                schema: "Sale",
                table: "CreditWithdrawalRequest",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_category_category_id",
                table: "discount_category",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_category_discount_id",
                table: "discount_category",
                column: "discount_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_manufacturer_discount_id",
                table: "discount_manufacturer",
                column: "discount_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_manufacturer_manufacturer_id",
                table: "discount_manufacturer",
                column: "manufacturer_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_product_discount_id",
                table: "discount_product",
                column: "discount_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_product_product_id",
                table: "discount_product",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_email_inbox_attachment_email_inbox_id",
                schema: "Crm",
                table: "EmailInboxAttachment",
                column: "email_inbox_id");

            migrationBuilder.CreateIndex(
                name: "ix_email_inbox_from_address_email_inbox_id",
                schema: "Crm",
                table: "EmailInboxFromAddress",
                column: "email_inbox_id");

            migrationBuilder.CreateIndex(
                name: "ix_email_inbox_to_address_email_inbox_id",
                schema: "Crm",
                table: "EmailInboxToAddress",
                column: "email_inbox_id");

            migrationBuilder.CreateIndex(
                name: "ix_email_outbox_replay_to_id",
                schema: "Crm",
                table: "EmailOutbox",
                column: "replay_to_id");

            migrationBuilder.CreateIndex(
                name: "ix_email_outbox_attachment_email_outbox_id",
                schema: "Crm",
                table: "EmailOutboxAttachment",
                column: "email_outbox_id");

            migrationBuilder.CreateIndex(
                name: "ix_email_outbox_from_address_email_outbox_id",
                schema: "Crm",
                table: "EmailOutboxFromAddress",
                column: "email_outbox_id");

            migrationBuilder.CreateIndex(
                name: "ix_email_outbox_to_address_email_outbox_id",
                schema: "Crm",
                table: "EmailOutboxToAddress",
                column: "email_outbox_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_upload_user_id",
                schema: "FS",
                table: "FileUpload",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_code",
                schema: "Sale",
                table: "GiftCard",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_purchase_id",
                schema: "Sale",
                table: "GiftCard",
                column: "purchase_id");

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_purchased_by_user_id",
                schema: "Sale",
                table: "GiftCard",
                column: "purchased_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_redeemed_by_user_id",
                schema: "Sale",
                table: "GiftCard",
                column: "redeemed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_status",
                schema: "Sale",
                table: "GiftCard",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_purchase_issued_gift_card_id",
                schema: "Sale",
                table: "GiftCardPurchase",
                column: "issued_gift_card_id");

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_purchase_payment_id",
                schema: "Sale",
                table: "GiftCardPurchase",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_purchase_payment_status_id",
                schema: "Sale",
                table: "GiftCardPurchase",
                column: "payment_status_id");

            migrationBuilder.CreateIndex(
                name: "ix_gift_card_purchase_user_id",
                schema: "Sale",
                table: "GiftCardPurchase",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_instagram_comment_commented_at_utc",
                schema: "Socials",
                table: "InstagramComment",
                column: "commented_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_instagram_comment_connection_id_media_id_commented_at_utc",
                schema: "Socials",
                table: "InstagramComment",
                columns: new[] { "connection_id", "media_id", "commented_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_instagram_comment_external_comment_id",
                schema: "Socials",
                table: "InstagramComment",
                column: "external_comment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_instagram_comment_matched_rule_id",
                schema: "Socials",
                table: "InstagramComment",
                column: "matched_rule_id");

            migrationBuilder.CreateIndex(
                name: "ix_instagram_comment_rule_connection_id_is_active_priority",
                schema: "Socials",
                table: "InstagramCommentRule",
                columns: new[] { "connection_id", "is_active", "priority" });

            migrationBuilder.CreateIndex(
                name: "ix_instagram_connection_instagram_user_id",
                schema: "Socials",
                table: "InstagramConnection",
                column: "instagram_user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_instagram_connection_is_active",
                schema: "Socials",
                table: "InstagramConnection",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_instagram_conversation_connection_id_participant_ig_sid",
                schema: "Socials",
                table: "InstagramConversation",
                columns: new[] { "connection_id", "participant_ig_sid" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_instagram_conversation_last_message_at_utc",
                schema: "Socials",
                table: "InstagramConversation",
                column: "last_message_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_instagram_media_job_connection_id",
                schema: "Socials",
                table: "InstagramMediaJob",
                column: "connection_id");

            migrationBuilder.CreateIndex(
                name: "ix_instagram_media_job_created_at_utc",
                schema: "Socials",
                table: "InstagramMediaJob",
                column: "created_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_instagram_media_job_status_scheduled_at_utc",
                schema: "Socials",
                table: "InstagramMediaJob",
                columns: new[] { "status", "scheduled_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_instagram_message_conversation_id_sent_at_utc",
                schema: "Socials",
                table: "InstagramMessage",
                columns: new[] { "conversation_id", "sent_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_instagram_message_external_message_id",
                schema: "Socials",
                table: "InstagramMessage",
                column: "external_message_id");

            migrationBuilder.CreateIndex(
                name: "ix_link_image_preview_id",
                schema: "Cms",
                table: "Link",
                column: "image_preview_id");

            migrationBuilder.CreateIndex(
                name: "ix_link_link_section_id",
                schema: "Cms",
                table: "Link",
                column: "link_section_id");

            migrationBuilder.CreateIndex(
                name: "ix_link_user_id",
                schema: "Cms",
                table: "Link",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_manufacturer_display_order",
                schema: "Sale",
                table: "Manufacturer",
                column: "display_order");

            migrationBuilder.CreateIndex(
                name: "ix_manufacturer_image_preview_id",
                schema: "Sale",
                table: "Manufacturer",
                column: "image_preview_id");

            migrationBuilder.CreateIndex(
                name: "ix_menu_parent_id",
                schema: "Cms",
                table: "Menu",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_message_from_user_id",
                schema: "Crm",
                table: "Message",
                column: "from_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_message_attachment_message_id",
                schema: "Crm",
                table: "MessageAttachment",
                column: "message_id");

            migrationBuilder.CreateIndex(
                name: "ix_message_user_message_id",
                schema: "Crm",
                table: "MessageUser",
                column: "message_id");

            migrationBuilder.CreateIndex(
                name: "ix_message_user_to_user_id",
                schema: "Crm",
                table: "MessageUser",
                column: "to_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_notification_activity_audience_created_on_utc",
                schema: "Crm",
                table: "NotificationActivity",
                columns: new[] { "audience", "created_on_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_notification_activity_created_on_utc",
                schema: "Crm",
                table: "NotificationActivity",
                column: "created_on_utc");

            migrationBuilder.CreateIndex(
                name: "ix_notification_activity_user_id_created_on_utc",
                schema: "Crm",
                table: "NotificationActivity",
                columns: new[] { "user_id", "created_on_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_order_address_id",
                schema: "Sale",
                table: "Order",
                column: "address_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_created_on_utc",
                schema: "Sale",
                table: "Order",
                column: "created_on_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_order_payment_id",
                schema: "Sale",
                table: "Order",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_shipment_id",
                schema: "Sale",
                table: "Order",
                column: "shipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_user_id",
                schema: "Sale",
                table: "Order",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_discount_discount_id_order_id",
                schema: "Sale",
                table: "OrderDiscount",
                columns: new[] { "discount_id", "order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_order_discount_order_id",
                schema: "Sale",
                table: "OrderDiscount",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_item_discount_id",
                schema: "Sale",
                table: "OrderItem",
                column: "discount_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_item_order_id",
                schema: "Sale",
                table: "OrderItem",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_item_product_variant_id",
                schema: "Sale",
                table: "OrderItem",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_note_order_id",
                schema: "Sale",
                table: "OrderNote",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_note_user_id",
                schema: "Sale",
                table: "OrderNote",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_return_item_order_item_id",
                schema: "Sale",
                table: "OrderReturnItem",
                column: "order_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_return_item_order_return_request_id",
                schema: "Sale",
                table: "OrderReturnItem",
                column: "order_return_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_return_request_created_on_utc",
                schema: "Sale",
                table: "OrderReturnRequest",
                column: "created_on_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_order_return_request_order_id",
                schema: "Sale",
                table: "OrderReturnRequest",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_return_request_processed_by_user_id",
                schema: "Sale",
                table: "OrderReturnRequest",
                column: "processed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_order_return_request_status",
                schema: "Sale",
                table: "OrderReturnRequest",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_order_return_request_user_id",
                schema: "Sale",
                table: "OrderReturnRequest",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_page_editor_id",
                schema: "Cms",
                table: "Page",
                column: "editor_id");

            migrationBuilder.CreateIndex(
                name: "ix_page_writer_id",
                schema: "Cms",
                table: "Page",
                column: "writer_id");

            migrationBuilder.CreateIndex(
                name: "ix_page_tag_page_id",
                schema: "Cms",
                table: "PageTag",
                column: "page_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_credit_top_up_id",
                schema: "Sale",
                table: "Payment",
                column: "credit_top_up_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_gift_card_purchase_id",
                schema: "Sale",
                table: "Payment",
                column: "gift_card_purchase_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_order_id",
                schema: "Sale",
                table: "Payment",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_purpose",
                schema: "Sale",
                table: "Payment",
                column: "purpose");

            migrationBuilder.CreateIndex(
                name: "ix_payment_transaction_tracking_code",
                schema: "Sale",
                table: "Payment",
                column: "transaction_tracking_code",
                unique: true,
                filter: "\"transaction_tracking_code\" IS NOT NULL AND \"transaction_tracking_code\" <> ''");

            migrationBuilder.CreateIndex(
                name: "ix_payment_user_id",
                schema: "Sale",
                table: "Payment",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_permission_role_roles_id",
                schema: "Auth",
                table: "permission_role",
                column: "roles_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_create_user_id",
                schema: "Sale",
                table: "Product",
                column: "create_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_image_preview_id",
                schema: "Sale",
                table: "Product",
                column: "image_preview_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_name",
                schema: "Sale",
                table: "Product",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_published_deleted_id",
                schema: "Sale",
                table: "Product",
                columns: new[] { "published", "deleted", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_product_sku",
                schema: "Sale",
                table: "Product",
                column: "sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_slug",
                schema: "Sale",
                table: "Product",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_tax_category_id",
                schema: "Sale",
                table: "Product",
                column: "tax_category_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_update_user_id",
                schema: "Sale",
                table: "Product",
                column: "update_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_attribute_attribute_type",
                schema: "Sale",
                table: "ProductAttribute",
                column: "attribute_type");

            migrationBuilder.CreateIndex(
                name: "ix_product_attribute_display_order",
                schema: "Sale",
                table: "ProductAttribute",
                column: "display_order");

            migrationBuilder.CreateIndex(
                name: "ix_product_attribute_image_preview_id",
                schema: "Sale",
                table: "ProductAttribute",
                column: "image_preview_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_attribute_key",
                schema: "Sale",
                table: "ProductAttribute",
                column: "key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_bundle_bundle_id",
                schema: "Sale",
                table: "ProductBundle",
                column: "bundle_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_bundle_bundle_id_product_id",
                schema: "Sale",
                table: "ProductBundle",
                columns: new[] { "bundle_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_bundle_product_id",
                schema: "Sale",
                table: "ProductBundle",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_category_category_id",
                schema: "Sale",
                table: "ProductCategory",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_category_category_id_product_id",
                schema: "Sale",
                table: "ProductCategory",
                columns: new[] { "category_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_category_product_id",
                schema: "Sale",
                table: "ProductCategory",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_image_image_id",
                schema: "Sale",
                table: "ProductImage",
                column: "image_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_image_image_id_product_id",
                schema: "Sale",
                table: "ProductImage",
                columns: new[] { "image_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_image_product_id",
                schema: "Sale",
                table: "ProductImage",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_inventory_variant_id",
                schema: "Sale",
                table: "ProductInventory",
                column: "variant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_inventory_transaction_product_inventory_id",
                schema: "Sale",
                table: "ProductInventoryTransaction",
                column: "product_inventory_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_manufacturer_manufacturer_id",
                schema: "Sale",
                table: "ProductManufacturer",
                column: "manufacturer_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_manufacturer_manufacturer_id_product_id",
                schema: "Sale",
                table: "ProductManufacturer",
                columns: new[] { "manufacturer_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_manufacturer_product_id",
                schema: "Sale",
                table: "ProductManufacturer",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_product_attribute_attribute_id",
                schema: "Sale",
                table: "ProductProductAttribute",
                column: "attribute_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_product_attribute_attribute_id_product_id",
                schema: "Sale",
                table: "ProductProductAttribute",
                columns: new[] { "attribute_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_product_attribute_product_id",
                schema: "Sale",
                table: "ProductProductAttribute",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_product_tag_product_id",
                schema: "Sale",
                table: "ProductProductTag",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_product_tag_product_tag_id_product_id",
                schema: "Sale",
                table: "ProductProductTag",
                columns: new[] { "product_tag_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_review_product_id",
                schema: "Sale",
                table: "ProductReview",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_review_user_id",
                schema: "Sale",
                table: "ProductReview",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_review_helpfulness_product_review_id",
                schema: "Sale",
                table: "ProductReviewHelpfulness",
                column: "product_review_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_review_helpfulness_user_id",
                schema: "Sale",
                table: "ProductReviewHelpfulness",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_tag_name",
                schema: "Sale",
                table: "ProductTag",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_variant_product_id",
                schema: "Sale",
                table: "ProductVariant",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_variant_sku",
                schema: "Sale",
                table: "ProductVariant",
                column: "sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_variant_attribute_attribute_id",
                schema: "Sale",
                table: "ProductVariantAttribute",
                column: "attribute_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_variant_attribute_variant_id_attribute_id",
                schema: "Sale",
                table: "ProductVariantAttribute",
                columns: new[] { "variant_id", "attribute_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_push_subscription_endpoint",
                schema: "Crm",
                table: "PushSubscription",
                column: "endpoint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_push_subscription_user_id",
                schema: "Crm",
                table: "PushSubscription",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_related_product_product_id1",
                schema: "Sale",
                table: "RelatedProduct",
                column: "product_id1");

            migrationBuilder.CreateIndex(
                name: "ix_related_product_product_id1_product_id2",
                schema: "Sale",
                table: "RelatedProduct",
                columns: new[] { "product_id1", "product_id2" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_related_product_product_id2",
                schema: "Sale",
                table: "RelatedProduct",
                column: "product_id2");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "Auth",
                table: "Role",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_role_claim_role_id",
                schema: "Auth",
                table: "RoleClaim",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_search_term_count_last_searched_on_utc",
                schema: "Sale",
                table: "SearchTerm",
                columns: new[] { "count", "last_searched_on_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_search_term_keyword",
                schema: "Sale",
                table: "SearchTerm",
                column: "keyword",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_search_term_last_result_count",
                schema: "Sale",
                table: "SearchTerm",
                column: "last_result_count");

            migrationBuilder.CreateIndex(
                name: "ix_shipment_order_id",
                schema: "Sale",
                table: "Shipment",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipment_item_order_item_id",
                schema: "Sale",
                table: "ShipmentItem",
                column: "order_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipment_item_shipment_id",
                schema: "Sale",
                table: "ShipmentItem",
                column: "shipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_shopping_cart_item_id",
                schema: "Sale",
                table: "ShoppingCartItem",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_shopping_cart_item_product_variant_id",
                schema: "Sale",
                table: "ShoppingCartItem",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_shopping_cart_item_user_id",
                schema: "Sale",
                table: "ShoppingCartItem",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_slideshow_preview_image_id",
                schema: "Cms",
                table: "Slideshow",
                column: "preview_image_id");

            migrationBuilder.CreateIndex(
                name: "ix_slideshow_user_id",
                schema: "Cms",
                table: "Slideshow",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_state_province_country_id",
                schema: "Sale",
                table: "StateProvince",
                column: "country_id");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_account_user_id",
                schema: "Sale",
                table: "StoreCreditAccount",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_created_on_utc",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "created_on_utc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_credit_top_up_id",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "credit_top_up_id");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_credit_withdrawal_request_id",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "credit_withdrawal_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_gift_card_id",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "gift_card_id");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_gift_card_id1",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "gift_card_id",
                unique: true,
                filter: "gift_card_id IS NOT NULL AND transaction_type = 2");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_order_id",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_order_return_request_id",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "order_return_request_id",
                unique: true,
                filter: "order_return_request_id IS NOT NULL AND transaction_type = 3");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_order_return_request_id1",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "order_return_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_store_credit_transaction_store_credit_account_id",
                schema: "Sale",
                table: "StoreCreditTransaction",
                column: "store_credit_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_subscribe_subscribe_label_id",
                schema: "Crm",
                table: "Subscribe",
                column: "subscribe_label_id");

            migrationBuilder.CreateIndex(
                name: "ix_tax_rate_country_id",
                schema: "Sale",
                table: "TaxRate",
                column: "country_id");

            migrationBuilder.CreateIndex(
                name: "ix_tax_rate_tax_category_id",
                schema: "Sale",
                table: "TaxRate",
                column: "tax_category_id");

            migrationBuilder.CreateIndex(
                name: "ix_topic_parent_id",
                schema: "Cms",
                table: "Topic",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "Auth",
                table: "User",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "Auth",
                table: "User",
                column: "normalized_user_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_claim_user_id",
                schema: "Auth",
                table: "UserClaim",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_login_user_id",
                schema: "Auth",
                table: "UserLogin",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_role_role_id",
                schema: "Auth",
                table: "UserRole",
                column: "role_id");

            migrationBuilder.AddForeignKey(
                name: "FK_CreditTopUp_Payment",
                schema: "Sale",
                table: "CreditTopUp",
                column: "payment_id",
                principalSchema: "Sale",
                principalTable: "Payment",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_GiftCard_Purchase",
                schema: "Sale",
                table: "GiftCard",
                column: "purchase_id",
                principalSchema: "Sale",
                principalTable: "GiftCardPurchase",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GiftCardPurchase_Payment",
                schema: "Sale",
                table: "GiftCardPurchase",
                column: "payment_id",
                principalSchema: "Sale",
                principalTable: "Payment",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_order_payment_payment_id",
                schema: "Sale",
                table: "Order",
                column: "payment_id",
                principalSchema: "Sale",
                principalTable: "Payment",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_address_user_user_id",
                schema: "Sale",
                table: "Address");

            migrationBuilder.DropForeignKey(
                name: "FK_CreditTopUp_User",
                schema: "Sale",
                table: "CreditTopUp");

            migrationBuilder.DropForeignKey(
                name: "FK_GiftCard_Purchaser",
                schema: "Sale",
                table: "GiftCard");

            migrationBuilder.DropForeignKey(
                name: "FK_GiftCard_Redeemer",
                schema: "Sale",
                table: "GiftCard");

            migrationBuilder.DropForeignKey(
                name: "FK_GiftCardPurchase_User",
                schema: "Sale",
                table: "GiftCardPurchase");

            migrationBuilder.DropForeignKey(
                name: "FK_Order_User",
                schema: "Sale",
                table: "Order");

            migrationBuilder.DropForeignKey(
                name: "FK_Payment_User",
                schema: "Sale",
                table: "Payment");

            migrationBuilder.DropForeignKey(
                name: "fk_address_country_country_id",
                schema: "Sale",
                table: "Address");

            migrationBuilder.DropForeignKey(
                name: "FK_StateProvince_Country",
                schema: "Sale",
                table: "StateProvince");

            migrationBuilder.DropForeignKey(
                name: "fk_address_state_province_state_province_id",
                schema: "Sale",
                table: "Address");

            migrationBuilder.DropForeignKey(
                name: "FK_CreditTopUp_Payment",
                schema: "Sale",
                table: "CreditTopUp");

            migrationBuilder.DropForeignKey(
                name: "FK_GiftCardPurchase_Payment",
                schema: "Sale",
                table: "GiftCardPurchase");

            migrationBuilder.DropForeignKey(
                name: "fk_order_payment_payment_id",
                schema: "Sale",
                table: "Order");

            migrationBuilder.DropForeignKey(
                name: "FK_GiftCard_Purchase",
                schema: "Sale",
                table: "GiftCard");

            migrationBuilder.DropTable(
                name: "AbandonedCartReminder",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ArticleTag",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "ArticleTopic",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "discount_category");

            migrationBuilder.DropTable(
                name: "discount_manufacturer");

            migrationBuilder.DropTable(
                name: "discount_product");

            migrationBuilder.DropTable(
                name: "EmailInboxAttachment",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "EmailInboxFromAddress",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "EmailInboxToAddress",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "EmailOutboxAttachment",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "EmailOutboxFromAddress",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "EmailOutboxToAddress",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "InstagramComment",
                schema: "Socials");

            migrationBuilder.DropTable(
                name: "InstagramMediaJob",
                schema: "Socials");

            migrationBuilder.DropTable(
                name: "InstagramMessage",
                schema: "Socials");

            migrationBuilder.DropTable(
                name: "language",
                schema: "infra");

            migrationBuilder.DropTable(
                name: "Link",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "Menu",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "MessageAttachment",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "MessageUser",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "NotificationActivity",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "OrderDiscount",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "OrderNote",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "OrderReturnItem",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "PageTag",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "permission_role",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "ProductBundle",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductCategory",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductImage",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductInventoryTransaction",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductManufacturer",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductProductAttribute",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductProductTag",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductReviewHelpfulness",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductVariantAttribute",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "PushSubscription",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "RelatedProduct",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "RoleClaim",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "SearchTerm",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "setting",
                schema: "infra");

            migrationBuilder.DropTable(
                name: "ShipmentItem",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ShoppingCartItem",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Slideshow",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "StoreCreditTransaction",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Subscribe",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "TaxRate",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "UserClaim",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "UserLogin",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "UserRole",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "UserToken",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "Article",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "Topic",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "EmailOutbox",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "InstagramCommentRule",
                schema: "Socials");

            migrationBuilder.DropTable(
                name: "InstagramConversation",
                schema: "Socials");

            migrationBuilder.DropTable(
                name: "LinkSection",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "Message",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "Page",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "Tag",
                schema: "Cms");

            migrationBuilder.DropTable(
                name: "Permission",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "Bundle",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Category",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductInventory",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Manufacturer",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductTag",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductReview",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "ProductAttribute",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "OrderItem",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Shipment",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "StoreCreditAccount",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "OrderReturnRequest",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "CreditWithdrawalRequest",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "SubscribeLabel",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "Role",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "EmailInbox",
                schema: "Crm");

            migrationBuilder.DropTable(
                name: "InstagramConnection",
                schema: "Socials");

            migrationBuilder.DropTable(
                name: "ProductVariant",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Discount",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Product",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "FileUpload",
                schema: "FS");

            migrationBuilder.DropTable(
                name: "TaxCategory",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "User",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "Country",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "StateProvince",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Payment",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "CreditTopUp",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Order",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "Address",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "GiftCardPurchase",
                schema: "Sale");

            migrationBuilder.DropTable(
                name: "GiftCard",
                schema: "Sale");
        }
    }
}
