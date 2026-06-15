using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportingData.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalImportSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "external_import_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CacheKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Provider = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PayloadJson = table.Column<string>(type: "text", nullable: false),
                    FetchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_external_import_snapshots", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_external_import_snapshots_CacheKey",
                table: "external_import_snapshots",
                column: "CacheKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_external_import_snapshots_ExpiresAtUtc",
                table: "external_import_snapshots",
                column: "ExpiresAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "external_import_snapshots");
        }
    }
}
