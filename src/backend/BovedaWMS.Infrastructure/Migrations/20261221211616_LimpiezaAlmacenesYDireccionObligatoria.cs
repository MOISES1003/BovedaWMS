using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BovedaWMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LimpiezaAlmacenesYDireccionObligatoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Enmienda spec-002 (2026-12-21): se limpia la estructura física de
            // desarrollo (incluidas las zonas «General» y puntos «GENERAL»
            // sembrados antes) para empezar de nuevo sin datos hardcodeados.
            // Orden por FKs Restrict: ubicaciones → zonas → almacenes.
            migrationBuilder.Sql("""
                DELETE FROM ubicaciones;
                DELETE FROM zonas;
                DELETE FROM almacenes;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Direccion",
                table: "almacenes",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Direccion",
                table: "almacenes",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);
        }
    }
}
