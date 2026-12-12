using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Refugio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AdoptionFinalizedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FinalizedAt",
                table: "Adoptions",
                type: "TEXT",
                nullable: true);

            // Backfill: the user-entered AdoptionDate, else the last update, else the submission.
            migrationBuilder.Sql(
                "UPDATE Adoptions SET FinalizedAt = COALESCE(AdoptionDate, UpdatedAt, CreatedAt) WHERE Status = 'Finalized';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FinalizedAt",
                table: "Adoptions");
        }
    }
}
