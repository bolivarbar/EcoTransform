using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoTransform.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgregarActivoALotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Activo",
                schema: "abastecimiento",
                table: "Lotes",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Activo",
                schema: "abastecimiento",
                table: "Lotes");
        }
    }
}
