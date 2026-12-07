using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoTransform.Api.Migrations
{
    /// <inheritdoc />
    public partial class MoverTablasAEsquemas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "abastecimiento");

            migrationBuilder.EnsureSchema(
                name: "produccion");

            migrationBuilder.EnsureSchema(
                name: "catalogo");

            migrationBuilder.EnsureSchema(
                name: "seguridad");

            migrationBuilder.RenameTable(
                name: "Usuarios",
                newName: "Usuarios",
                newSchema: "seguridad");

            migrationBuilder.RenameTable(
                name: "TiposMaterial",
                newName: "TiposMaterial",
                newSchema: "catalogo");

            migrationBuilder.RenameTable(
                name: "Proveedores",
                newName: "Proveedores",
                newSchema: "abastecimiento");

            migrationBuilder.RenameTable(
                name: "Productos",
                newName: "Productos",
                newSchema: "produccion");

            migrationBuilder.RenameTable(
                name: "Lotes",
                newName: "Lotes",
                newSchema: "abastecimiento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Usuarios",
                schema: "seguridad",
                newName: "Usuarios");

            migrationBuilder.RenameTable(
                name: "TiposMaterial",
                schema: "catalogo",
                newName: "TiposMaterial");

            migrationBuilder.RenameTable(
                name: "Proveedores",
                schema: "abastecimiento",
                newName: "Proveedores");

            migrationBuilder.RenameTable(
                name: "Productos",
                schema: "produccion",
                newName: "Productos");

            migrationBuilder.RenameTable(
                name: "Lotes",
                schema: "abastecimiento",
                newName: "Lotes");
        }
    }
}
