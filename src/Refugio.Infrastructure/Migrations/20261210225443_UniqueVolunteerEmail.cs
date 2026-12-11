using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Refugio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UniqueVolunteerEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Login compares lower-case emails, so emails that differ only in case are duplicates.
            // Abort with a readable message (the CHECK constraint's name) instead of lower-casing
            // them into a unique-index violation. Fix the duplicates by hand, then migrate again.
            migrationBuilder.Sql("""
                CREATE TEMP TABLE "__VolunteerEmailCheck" (
                    "Duplicates" INTEGER CONSTRAINT "duplicate volunteer emails (ignoring case): fix them before migrating" CHECK ("Duplicates" = 0));
                INSERT INTO "__VolunteerEmailCheck"
                    SELECT COUNT(*) FROM (
                        SELECT lower(trim("Email")) FROM "Volunteers" GROUP BY lower(trim("Email")) HAVING COUNT(*) > 1);
                DROP TABLE "__VolunteerEmailCheck";
                """);
            migrationBuilder.Sql("""UPDATE "Volunteers" SET "Email" = lower(trim("Email"));""");

            migrationBuilder.CreateIndex(
                name: "IX_Volunteers_Email",
                table: "Volunteers",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Volunteers_Email",
                table: "Volunteers");
        }
    }
}
