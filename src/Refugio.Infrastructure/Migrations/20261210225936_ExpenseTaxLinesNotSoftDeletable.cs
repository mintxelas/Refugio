using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Refugio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ExpenseTaxLinesNotSoftDeletable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Lines soft-deleted together with their expense come back as live parts of it. The
            // interceptor stamped each row separately, so "together" means within one second.
            migrationBuilder.Sql("""
                UPDATE "ExpenseTaxLines" SET "DeletedAt" = NULL
                WHERE "DeletedAt" IS NOT NULL AND EXISTS (
                    SELECT 1 FROM "Expenses" e
                    WHERE e."Id" = "ExpenseTaxLines"."ExpenseId" AND e."DeletedAt" IS NOT NULL
                      AND abs(julianday(e."DeletedAt") - julianday("ExpenseTaxLines"."DeletedAt")) * 86400 < 1);
                """);
            // The other soft-deleted lines were replaced by edits: delete them for real.
            migrationBuilder.Sql("""DELETE FROM "ExpenseTaxLines" WHERE "DeletedAt" IS NOT NULL;""");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "ExpenseTaxLines");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "ExpenseTaxLines",
                type: "TEXT",
                nullable: true);
        }
    }
}
