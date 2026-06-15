using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportingData.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSofaScorePlayerProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HeightCm",
                table: "players",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nationality",
                table: "players",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreferredFoot",
                table: "players",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SofaScorePlayerId",
                table: "players",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_players_SofaScorePlayerId",
                table: "players",
                column: "SofaScorePlayerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_players_SofaScorePlayerId",
                table: "players");

            migrationBuilder.DropColumn(
                name: "HeightCm",
                table: "players");

            migrationBuilder.DropColumn(
                name: "Nationality",
                table: "players");

            migrationBuilder.DropColumn(
                name: "PreferredFoot",
                table: "players");

            migrationBuilder.DropColumn(
                name: "SofaScorePlayerId",
                table: "players");
        }
    }
}
