using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Speranta.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "activity",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    kind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    submission_id = table.Column<int>(type: "INTEGER", nullable: false),
                    text = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    actor_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_activity", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "admin_invites",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    email = table.Column<string>(type: "TEXT", maxLength: 254, nullable: false),
                    token_hash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    display_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    invited_by_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    expires_at = table.Column<string>(type: "TEXT", nullable: false),
                    accepted_at = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_admin_invites", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "contact_messages",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    first_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    last_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    email = table.Column<string>(type: "TEXT", maxLength: 254, nullable: false),
                    subject = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    body = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: false),
                    status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contact_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    file_name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    content_type = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    size_bytes = table.Column<long>(type: "INTEGER", nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_files", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "kids_groups",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    label = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    start = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    end = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kids_groups", x => x.id);
                    table.CheckConstraint("ck_kids_group_ordered", "\"end\" > start");
                });

            migrationBuilder.CreateTable(
                name: "kids_signups",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    parent_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "TEXT", maxLength: 254, nullable: true),
                    child_first_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    child_age = table.Column<int>(type: "INTEGER", nullable: true),
                    participated_before = table.Column<bool>(type: "INTEGER", nullable: false),
                    message = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    internal_note = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kids_signups", x => x.id);
                    table.CheckConstraint("ck_kids_signup_age", "child_age IS NULL OR child_age BETWEEN 0 AND 18");
                });

            migrationBuilder.CreateTable(
                name: "mail_status",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false),
                    last_success_at = table.Column<string>(type: "TEXT", nullable: true),
                    last_failure_at = table.Column<string>(type: "TEXT", nullable: true),
                    last_error = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    last_check_at = table.Column<string>(type: "TEXT", nullable: true),
                    last_check_ok = table.Column<bool>(type: "INTEGER", nullable: true),
                    last_alert_at = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mail_status", x => x.id);
                    table.CheckConstraint("ck_mail_status_singleton", "id = 1");
                });

            migrationBuilder.CreateTable(
                name: "outbox_emails",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    to = table.Column<string>(type: "TEXT", maxLength: 254, nullable: false),
                    subject = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    html_body = table.Column<string>(type: "TEXT", nullable: false),
                    kind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    submission_id = table.Column<int>(type: "INTEGER", nullable: true),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    attempts = table.Column<int>(type: "INTEGER", nullable: false),
                    next_attempt_at = table.Column<string>(type: "TEXT", nullable: false),
                    sent_at = table.Column<string>(type: "TEXT", nullable: true),
                    last_error = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_emails", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "push_subscriptions",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    endpoint = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    p256dh = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    auth = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_push_subscriptions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "service_times",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    day = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    start = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    end = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_times", x => x.id);
                    table.CheckConstraint("ck_service_time_ordered", "\"end\" > start");
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    display_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    user_name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    password_hash = table.Column<string>(type: "TEXT", nullable: true),
                    security_stamp = table.Column<string>(type: "TEXT", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "TEXT", nullable: true),
                    phone_number = table.Column<string>(type: "TEXT", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    lockout_end = table.Column<string>(type: "TEXT", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    access_failed_count = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "announcements",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    body_html = table.Column<string>(type: "TEXT", maxLength: 100000, nullable: false),
                    cover_file_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    publish_at = table.Column<string>(type: "TEXT", nullable: true),
                    show_on_home = table.Column<bool>(type: "INTEGER", nullable: false),
                    first_published_at = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_announcements", x => x.id);
                    table.ForeignKey(
                        name: "fk_announcements_files_cover_file_id",
                        column: x => x.cover_file_id,
                        principalTable: "files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "books",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    slug = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    is_available = table.Column<bool>(type: "INTEGER", nullable: false),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false),
                    asks_age_group = table.Column<bool>(type: "INTEGER", nullable: false),
                    asks_bible_at_home = table.Column<bool>(type: "INTEGER", nullable: false),
                    allows_pickup = table.Column<bool>(type: "INTEGER", nullable: false),
                    is_for_children = table.Column<bool>(type: "INTEGER", nullable: false),
                    heading = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    blurb = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    lead = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    paragraphs = table.Column<string>(type: "TEXT", nullable: false),
                    benefits = table.Column<string>(type: "TEXT", nullable: false),
                    closing = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    form_eyebrow = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    form_title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    cover_file_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    banner_file_id = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_books", x => x.id);
                    table.ForeignKey(
                        name: "fk_books_files_banner_file_id",
                        column: x => x.banner_file_id,
                        principalTable: "files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_books_files_cover_file_id",
                        column: x => x.cover_file_id,
                        principalTable: "files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "site_settings",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false),
                    kids_phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    flyer_file_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    flyer_downloads = table.Column<int>(type: "INTEGER", nullable: false),
                    smtp_password_protected = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    vapid_public_key = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    vapid_private_key_protected = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_site_settings", x => x.id);
                    table.CheckConstraint("ck_site_settings_singleton", "id = 1");
                    table.ForeignKey(
                        name: "fk_site_settings_files_flyer_file_id",
                        column: x => x.flyer_file_id,
                        principalTable: "files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "role_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    role_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    claim_type = table.Column<string>(type: "TEXT", nullable: true),
                    claim_value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_claims_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    claim_type = table.Column<string>(type: "TEXT", nullable: true),
                    claim_value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_claims_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_logins",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "TEXT", nullable: false),
                    provider_key = table.Column<string>(type: "TEXT", nullable: false),
                    provider_display_name = table.Column<string>(type: "TEXT", nullable: true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_logins", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_user_logins_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    role_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_tokens",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    login_provider = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_tokens", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_user_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "book_orders",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    book_id = table.Column<int>(type: "INTEGER", nullable: false),
                    full_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    delivery_method = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    address = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    age_group = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    has_bible_at_home = table.Column<bool>(type: "INTEGER", nullable: true),
                    status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    internal_note = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_book_orders", x => x.id);
                    table.ForeignKey(
                        name: "fk_book_orders_books_book_id",
                        column: x => x.book_id,
                        principalTable: "books",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "books",
                columns: new[] { "id", "allows_pickup", "asks_age_group", "asks_bible_at_home", "banner_file_id", "benefits", "blurb", "closing", "cover_file_id", "form_eyebrow", "form_title", "heading", "is_available", "is_for_children", "lead", "paragraphs", "slug", "sort_order", "title" },
                values: new object[,]
                {
                    { 1, false, true, true, null, "[\"Po\\u021Bi descoperi tu singur adev\\u0103rul Bibliei \\u0219i sfaturile lui Dumnezeu pentru tine.\",\"Dac\\u0103 nu ai \\u00EEnc\\u0103 o Biblie, ne bucur\\u0103m s\\u0103 \\u021Bi-o oferim noi, f\\u0103r\\u0103 niciun cost.\",\"Po\\u021Bi studia direct \\u00EEn lini\\u0219tea casei tale.\"]", "Biblia sau Sfânta Scriptură — Cartea care a schimbat milioane de vieți.", "Dă-ți o șansă să-L cunoști pe Dumnezeu prin Cuvântul Său.", null, "Comandă o Biblie", "Primește o Biblie gratuit", "Biblia sau Sfânta Scriptură", true, false, "Cauți sens? Răspunsuri? Vrei să afli ce rezervă viitorul?", "[\"S-ar putea ca r\\u0103spunsul s\\u0103 fie mai aproape dec\\u00E2t crezi \\u2014 \\u00EEntr-o Carte care a schimbat milioane de vie\\u021Bi. \\u00CE\\u021Bi oferim cadou o Biblie, complet gratuit.\",\"Dumnezeu are un mesaj personal pentru tine, iar fiecare pagin\\u0103 poate fi \\u00EEnceputul unei noi c\\u0103l\\u0103torii.\"]", "biblia", 1, "Biblia" },
                    { 2, false, true, false, null, "[]", "Ellen G. White despre Isus din Evanghelii, Mesia din profeții, Cel mort și înviat.", null, null, "Comandă cartea", "Primește gratuit „Viața lui Isus”", null, true, false, "Dacă ai ajuns pe această pagină, înseamnă că vrei să afli mai multe despre cine a fost Isus. Ne bucurăm să îți oferim această oportunitate!", "[\"Despre Isus din Nazaret s-a spus: \\u201ENiciodat\\u0103 n-a vorbit vreun om ca omul acesta\\u201D (Ioan 7:46). Despre autoarea c\\u0103r\\u021Bii Via\\u021Ba lui Isus s-ar putea spune: \\u201EPu\\u021Bini au scris ca ea despre Omul acesta.\\u201D\",\"Citind aceast\\u0103 carte, \\u00CEl vei descoperi pe adev\\u0103ratul Isus din Evanghelii, pe Mesia din profe\\u021Biile Vechiului Testament, pe Cel mort \\u0219i \\u00EEnviat. Pe Cel ce pl\\u00E2nge al\\u0103turi de cei suferinzi \\u0219i \\u00EEi \\u021Bine \\u00EEn bra\\u021Be pe cei mici.\",\"Nu va fi doar o lectur\\u0103, ci o \\u00EEnt\\u00E2lnire cu Acela care a spus: \\u201EEu sunt Calea, Adev\\u0103rul \\u0219i Via\\u021Ba.\\u201D\",\"Autoarea c\\u0103r\\u021Bii, Ellen G. White (1827 \\u2013 1915), a fost o persoan\\u0103 cu daruri spirituale remarcabile. A scris peste 40 de c\\u0103r\\u021Bi \\u0219i 5000 de articole pe teme diverse: religie, educa\\u021Bie, rela\\u021Bii sociale, profe\\u021Bie, s\\u0103n\\u0103tate \\u0219i management. Opera sa este tradus\\u0103 \\u00EEn multe limbi, iar \\u00EEn rom\\u00E2n\\u0103 sunt disponibile peste 50 de volume.\"]", "viata-lui-isus", 2, "Viața lui Isus" },
                    { 3, false, true, false, null, "[]", "Marea luptă dintre adevăr și minciună, de-a lungul istoriei lumii.", null, null, "Comandă cartea", "Primește gratuit „Tragedia veacurilor”", null, true, false, "Tragedia veacurilor se numără printre cele mai cunoscute și citite cărți ale scriitoarei creștine Ellen G. White, fiind a cincea dintr-o serie care prezintă istoria lumii din perspectiva Bibliei și a creștinismului.", "[\"Volumul acesta abordeaz\\u0103 luptele din trecut pentru a scoate \\u00EEn eviden\\u021B\\u0103 faptele \\u0219i principiile care vor influen\\u021Ba decisiv mersul lumii \\u0219i evenimentele viitoare. \\u00CEn paginile sale sunt dezv\\u0103luite scenele marii lupte dintre adev\\u0103r \\u0219i minciun\\u0103, \\u00EEn\\u0219el\\u0103ciunile lui Satana \\u0219i mijloacele prin care i se poate rezista cu succes. Cititorii vor g\\u0103si o solu\\u021Bie satisf\\u0103c\\u0103toare pentru marea problem\\u0103 a r\\u0103ului \\u0219i a suferin\\u021Bei \\u0219i vor descoperi dreptatea \\u0219i iubirea lui Dumnezeu.\"]", "tragedia-veacurilor", 3, "Tragedia veacurilor" },
                    { 4, false, true, false, null, "[]", "Un ABC al vieții spirituale, pas cu pas spre Isus Hristos.", null, null, "Comandă cartea", "Primește gratuit „Calea către Hristos”", null, true, false, "Acest ABC al vieții spirituale, un mic tratat în domeniul devoțiunii, își enunță chiar din titlu misiunea pe care o are.", "[\"Cartea \\u00EEl \\u00EEndrum\\u0103 pe cititor spre Isus Hristos, ca fiind Singurul care poate s\\u0103 \\u00EEmplineasc\\u0103 nevoile sufletului. Pa\\u0219ii celui care se simte nesigur sau cuprins de \\u00EEndoial\\u0103 sunt condu\\u0219i pe c\\u0103rarea p\\u0103cii, iar cel ce caut\\u0103 neprih\\u0103nirea \\u0219i des\\u0103v\\u00E2r\\u0219irea caracterului este \\u00EEndrumat, pas cu pas, pe calea adev\\u0103ratei vie\\u021Buiri cre\\u0219tine.\",\"Cartea dezv\\u0103luie secretul biruin\\u021Bei \\u0219i descoper\\u0103, \\u00EEntr-o manier\\u0103 simpl\\u0103, harul m\\u00E2ntuitor \\u0219i puterea sus\\u021Bin\\u0103toare a Marelui Prieten al \\u00EEntregii omeniri.\"]", "calea-catre-hristos", 4, "Calea către Hristos" },
                    { 5, true, false, false, null, "[\"Po\\u021Bi descoperi povestirile Bibliei \\u00EEmpreun\\u0103 cu copilul t\\u0103u, sau le poate descoperi \\u0219i el singur.\",\"Dac\\u0103 nu ai aceast\\u0103 carte, suntem bucuro\\u0219i s\\u0103 \\u021Bi-o oferim complet gratuit.\",\"Copilul t\\u0103u poate citi direct \\u00EEn lini\\u0219tea casei.\"]", "Scriptura pe înțelesul copiilor: limbaj clar și ilustrații pline de culoare.", "Dă-i o șansă copilului tău să-L cunoască pe Dumnezeu prin Cuvântul Său.", null, "Comandă cartea", "Primește gratuit „Biblia pentru elevi”", null, true, true, "„Biblia pentru elevi” este genul de carte care face Scriptura accesibilă, prietenoasă și plină de culoare pentru copilul tău.", "[\"Nu este doar o simpl\\u0103 Biblie, ci un ghid care \\u00EEl ajut\\u0103 s\\u0103 \\u00EEn\\u021Beleag\\u0103 mai u\\u0219or povestirile, personajele \\u0219i ideile biblice. Folose\\u0219te un limbaj clar, explica\\u021Bii scurte pe marginea paginii \\u0219i ilustra\\u021Bii atractive, \\u0219i este conceput\\u0103 \\u00EEn a\\u0219a fel \\u00EEnc\\u00E2t copilul t\\u0103u s\\u0103 citeasc\\u0103 singur povestirile biblice f\\u0103r\\u0103 s\\u0103 se plictiseasc\\u0103.\",\"Dac\\u0103 copilul t\\u0103u e mai mic \\u0219i \\u00EEnc\\u0103 nu \\u0219tie s\\u0103 citeasc\\u0103, i-o po\\u021Bi citi tu, descoperind \\u00EEmpreun\\u0103 momentele minunate din Biblie, eroii credin\\u021Bei, oamenii lui Dumnezeu care \\u0219i-au p\\u0103strat credin\\u021Ba chiar \\u0219i \\u00EEn momente grele.\"]", "biblia-pentru-elevi", 5, "Biblia pentru elevi" },
                    { 6, true, false, false, null, "[\"Po\\u021Bi descoperi minunatele povestiri ale Bibliei \\u00EEmpreun\\u0103 cu copilul t\\u0103u.\",\"Dac\\u0103 nu ai aceast\\u0103 carte, suntem bucuro\\u0219i s\\u0103 \\u021Bi-o oferim complet gratuit.\",\"Po\\u021Bi citi \\u00EEmpreun\\u0103 cu copilul direct \\u00EEn lini\\u0219tea casei tale.\"]", "Povestiri și versete biblice de citit împreună cu copilul.", "Dă-i o șansă copilului tău să-L cunoască pe Dumnezeu prin Cuvântul Său.", null, "Comandă cartea", "Primește gratuit „Mesajul lui Dumnezeu pentru tine”", null, true, true, "O colecție a celor mai importante povestiri și versete din Biblie, într-o traducere contemporană. Citindu-le la rând, capitol cu capitol, ajungi să cunoști Cuvântul lui Dumnezeu ca pe o povestire în desfășurare.", "[\"Cel mai interesant este c\\u0103 \\u0219i tu, ca p\\u0103rinte, ai un rol \\u00EEn aceast\\u0103 poveste. Cartea este conceput\\u0103 pentru a fi citit\\u0103 copiilor de c\\u0103tre p\\u0103rin\\u021Bi. Fiecare capitol al acestei edi\\u021Bii frumos ilustrate con\\u021Bine texte luate direct din Biblie, astfel c\\u0103 po\\u021Bi citi Cuv\\u00E2ntul lui Dumnezeu \\u00EEmpreun\\u0103 cu copilul t\\u0103u, a\\u0219a cum a fost scris.\",\"Cartea are de asemenea scurte explica\\u021Bii ale evenimentelor culturale \\u0219i istorice, ca s\\u0103 te ajute s\\u0103 urm\\u0103re\\u0219ti ac\\u021Biunea, \\u0219i c\\u00E2teva teme de reflec\\u021Bie despre cum se poate aplica textul la via\\u021Ba noastr\\u0103 de ast\\u0103zi.\"]", "mesajul-lui-dumnezeu-pentru-tine", 6, "Mesajul lui Dumnezeu pentru tine" }
                });

            migrationBuilder.InsertData(
                table: "kids_groups",
                columns: new[] { "id", "end", "label", "sort_order", "start" },
                values: new object[,]
                {
                    { 1, new TimeOnly(10, 50, 0), "Copii mici (până la 7 ani)", 1, new TimeOnly(10, 0, 0) },
                    { 2, new TimeOnly(10, 50, 0), "Copii între 7 și 14 ani", 2, new TimeOnly(9, 45, 0) }
                });

            migrationBuilder.InsertData(
                table: "mail_status",
                columns: new[] { "id", "last_alert_at", "last_check_at", "last_check_ok", "last_error", "last_failure_at", "last_success_at" },
                values: new object[] { 1, null, null, null, null, null, null });

            migrationBuilder.InsertData(
                table: "service_times",
                columns: new[] { "id", "day", "end", "sort_order", "start" },
                values: new object[,]
                {
                    { 1, "Friday", new TimeOnly(21, 0, 0), 1, new TimeOnly(20, 0, 0) },
                    { 2, "Saturday", new TimeOnly(12, 0, 0), 2, new TimeOnly(9, 0, 0) },
                    { 3, "Saturday", new TimeOnly(19, 0, 0), 3, new TimeOnly(18, 0, 0) }
                });

            migrationBuilder.InsertData(
                table: "site_settings",
                columns: new[] { "id", "flyer_downloads", "flyer_file_id", "kids_phone", "smtp_password_protected", "vapid_private_key_protected", "vapid_public_key" },
                values: new object[] { 1, 0, null, "0764 915 396", null, null, null });

            migrationBuilder.CreateIndex(
                name: "ix_activity_kind_submission_id_at",
                table: "activity",
                columns: new[] { "kind", "submission_id", "at" });

            migrationBuilder.CreateIndex(
                name: "ix_admin_invites_email",
                table: "admin_invites",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "ix_admin_invites_token_hash",
                table: "admin_invites",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_announcements_cover_file_id",
                table: "announcements",
                column: "cover_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_announcements_slug",
                table: "announcements",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_announcements_status_publish_at",
                table: "announcements",
                columns: new[] { "status", "publish_at" });

            migrationBuilder.CreateIndex(
                name: "ix_book_orders_book_id",
                table: "book_orders",
                column: "book_id");

            migrationBuilder.CreateIndex(
                name: "ix_book_orders_created_at",
                table: "book_orders",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_book_orders_status_created_at",
                table: "book_orders",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_books_banner_file_id",
                table: "books",
                column: "banner_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_books_cover_file_id",
                table: "books",
                column: "cover_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_books_slug",
                table: "books",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contact_messages_created_at",
                table: "contact_messages",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_contact_messages_status_created_at",
                table: "contact_messages",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_kids_signups_created_at",
                table: "kids_signups",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_kids_signups_status_created_at",
                table: "kids_signups",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_emails_kind_submission_id",
                table: "outbox_emails",
                columns: new[] { "kind", "submission_id" });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_emails_next_attempt_at",
                table: "outbox_emails",
                column: "next_attempt_at",
                filter: "sent_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_push_subscriptions_endpoint",
                table: "push_subscriptions",
                column: "endpoint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_push_subscriptions_user_id",
                table: "push_subscriptions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_role_claims_role_id",
                table: "role_claims",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "roles",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_site_settings_flyer_file_id",
                table: "site_settings",
                column: "flyer_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_claims_user_id",
                table: "user_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_logins_user_id",
                table: "user_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_role_id",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "users",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "users",
                column: "normalized_user_name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "activity");

            migrationBuilder.DropTable(
                name: "admin_invites");

            migrationBuilder.DropTable(
                name: "announcements");

            migrationBuilder.DropTable(
                name: "book_orders");

            migrationBuilder.DropTable(
                name: "contact_messages");

            migrationBuilder.DropTable(
                name: "kids_groups");

            migrationBuilder.DropTable(
                name: "kids_signups");

            migrationBuilder.DropTable(
                name: "mail_status");

            migrationBuilder.DropTable(
                name: "outbox_emails");

            migrationBuilder.DropTable(
                name: "push_subscriptions");

            migrationBuilder.DropTable(
                name: "role_claims");

            migrationBuilder.DropTable(
                name: "service_times");

            migrationBuilder.DropTable(
                name: "site_settings");

            migrationBuilder.DropTable(
                name: "user_claims");

            migrationBuilder.DropTable(
                name: "user_logins");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "user_tokens");

            migrationBuilder.DropTable(
                name: "books");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "files");
        }
    }
}
