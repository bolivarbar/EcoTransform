using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoTransform.Api.Migrations
{
    /// <inheritdoc />
    public partial class AgregarBloqueoAUsuarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "BloqueadoHasta",
                schema: "seguridad",
                table: "Usuarios",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IntentosFallidos",
                schema: "seguridad",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BloqueadoHasta",
                schema: "seguridad",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "IntentosFallidos",
                schema: "seguridad",
                table: "Usuarios");
        }
    }
}
