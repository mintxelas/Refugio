using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Refugio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteChildrenOfDeletedDogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A dog with live dependents can no longer be deleted. Dogs deleted before that rule
            // left live children behind: soft-delete them with the dog's own DeletedAt.
            foreach (var table in new[] { "Adoptions", "MedicalRecords", "Medications" })
                migrationBuilder.Sql($"""
                    UPDATE "{table}"
                    SET "DeletedAt" = (SELECT d."DeletedAt" FROM "Dogs" d WHERE d."Id" = "{table}"."DogId")
                    WHERE "DeletedAt" IS NULL
                      AND EXISTS (SELECT 1 FROM "Dogs" d WHERE d."Id" = "{table}"."DogId" AND d."DeletedAt" IS NOT NULL);
                    """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data-only migration: the stamped children cannot be told apart afterwards.
        }
    }
}
