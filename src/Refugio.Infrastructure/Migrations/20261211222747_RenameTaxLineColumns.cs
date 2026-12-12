using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Refugio.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameTaxLineColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Pairs are by meaning (EF guessed them by position): Base -> TaxBase, Importe -> IvaAmount.
            migrationBuilder.RenameColumn(name: "IvaPercent", table: "ExpenseTaxLines", newName: "IvaRate");
            migrationBuilder.RenameColumn(name: "Base", table: "ExpenseTaxLines", newName: "TaxBase");
            migrationBuilder.RenameColumn(name: "Importe", table: "ExpenseTaxLines", newName: "IvaAmount");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(name: "IvaRate", table: "ExpenseTaxLines", newName: "IvaPercent");
            migrationBuilder.RenameColumn(name: "TaxBase", table: "ExpenseTaxLines", newName: "Base");
            migrationBuilder.RenameColumn(name: "IvaAmount", table: "ExpenseTaxLines", newName: "Importe");
        }
    }
}
