using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoTransform.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgregarRegistradoPorALotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RegistradoPorId",
                table: "Lotes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_RegistradoPorId",
                table: "Lotes",
                column: "RegistradoPorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Lotes_Usuarios_RegistradoPorId",
                table: "Lotes",
                column: "RegistradoPorId",
                principalTable: "Usuarios",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lotes_Usuarios_RegistradoPorId",
                table: "Lotes");

            migrationBuilder.DropIndex(
                name: "IX_Lotes_RegistradoPorId",
                table: "Lotes");

            migrationBuilder.DropColumn(
                name: "RegistradoPorId",
                table: "Lotes");
        }
    }
}
