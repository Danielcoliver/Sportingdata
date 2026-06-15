using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportingData.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSofaScoreMetricContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_metrics_scope_reference",
                table: "metrics");

            migrationBuilder.AddColumn<long>(
                name: "SofaScoreTeamId",
                table: "teams",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SofaScoreEventId",
                table: "matches",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_teams_SofaScoreTeamId",
                table: "teams",
                column: "SofaScoreTeamId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_metrics_scope_reference",
                table: "metrics",
                sql: "(\"Scope\" = 1 AND \"PlayerId\" IS NOT NULL AND \"TeamId\" IS NULL) OR (\"Scope\" = 2 AND \"PlayerId\" IS NULL AND \"TeamId\" IS NOT NULL) OR (\"Scope\" = 3 AND \"PlayerId\" IS NULL AND \"TeamId\" IS NULL AND \"MatchId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_matches_SofaScoreEventId",
                table: "matches",
                column: "SofaScoreEventId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_teams_SofaScoreTeamId",
                table: "teams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_metrics_scope_reference",
                table: "metrics");

            migrationBuilder.DropIndex(
                name: "IX_matches_SofaScoreEventId",
                table: "matches");

            migrationBuilder.DropColumn(
                name: "SofaScoreTeamId",
                table: "teams");

            migrationBuilder.DropColumn(
                name: "SofaScoreEventId",
                table: "matches");

            migrationBuilder.AddCheckConstraint(
                name: "CK_metrics_scope_reference",
                table: "metrics",
                sql: "(\"Scope\" = 1 AND \"PlayerId\" IS NOT NULL AND \"TeamId\" IS NULL AND \"MatchId\" IS NULL) OR (\"Scope\" = 2 AND \"PlayerId\" IS NULL AND \"TeamId\" IS NOT NULL AND \"MatchId\" IS NULL) OR (\"Scope\" = 3 AND \"PlayerId\" IS NULL AND \"TeamId\" IS NULL AND \"MatchId\" IS NOT NULL)");
        }
    }
}
