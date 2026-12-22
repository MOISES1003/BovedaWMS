using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BovedaWMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TaxonomiaEstructura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_zonas_AlmacenId_Nombre",
                table: "zonas");

            migrationBuilder.DropIndex(
                name: "IX_ubicaciones_ZonaId_Codigo",
                table: "ubicaciones");

            migrationBuilder.DropColumn(
                name: "Nombre",
                table: "zonas");

            migrationBuilder.DropColumn(
                name: "Codigo",
                table: "ubicaciones");

            migrationBuilder.AddColumn<Guid>(
                name: "TaxonomiaZonaId",
                table: "zonas",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TaxonomiaPuntoId",
                table: "ubicaciones",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "taxonomia_puntos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActualizadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_taxonomia_puntos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_taxonomia_puntos_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "taxonomia_zonas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActualizadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_taxonomia_zonas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_taxonomia_zonas_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "taxonomia_zona_puntos",
                columns: table => new
                {
                    TaxonomiaZonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaxonomiaPuntoId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_taxonomia_zona_puntos", x => new { x.TaxonomiaZonaId, x.TaxonomiaPuntoId });
                    table.ForeignKey(
                        name: "FK_taxonomia_zona_puntos_taxonomia_puntos_TaxonomiaPuntoId",
                        column: x => x.TaxonomiaPuntoId,
                        principalTable: "taxonomia_puntos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_taxonomia_zona_puntos_taxonomia_zonas_TaxonomiaZonaId",
                        column: x => x.TaxonomiaZonaId,
                        principalTable: "taxonomia_zonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_zonas_AlmacenId_TaxonomiaZonaId",
                table: "zonas",
                columns: new[] { "AlmacenId", "TaxonomiaZonaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_zonas_TaxonomiaZonaId",
                table: "zonas",
                column: "TaxonomiaZonaId");

            migrationBuilder.CreateIndex(
                name: "IX_ubicaciones_TaxonomiaPuntoId",
                table: "ubicaciones",
                column: "TaxonomiaPuntoId");

            migrationBuilder.CreateIndex(
                name: "IX_ubicaciones_ZonaId_TaxonomiaPuntoId",
                table: "ubicaciones",
                columns: new[] { "ZonaId", "TaxonomiaPuntoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_taxonomia_puntos_EmpresaId_Codigo",
                table: "taxonomia_puntos",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_taxonomia_zona_puntos_TaxonomiaPuntoId",
                table: "taxonomia_zona_puntos",
                column: "TaxonomiaPuntoId");

            migrationBuilder.CreateIndex(
                name: "IX_taxonomia_zonas_EmpresaId_Nombre",
                table: "taxonomia_zonas",
                columns: new[] { "EmpresaId", "Nombre" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ubicaciones_taxonomia_puntos_TaxonomiaPuntoId",
                table: "ubicaciones",
                column: "TaxonomiaPuntoId",
                principalTable: "taxonomia_puntos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_zonas_taxonomia_zonas_TaxonomiaZonaId",
                table: "zonas",
                column: "TaxonomiaZonaId",
                principalTable: "taxonomia_zonas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ubicaciones_taxonomia_puntos_TaxonomiaPuntoId",
                table: "ubicaciones");

            migrationBuilder.DropForeignKey(
                name: "FK_zonas_taxonomia_zonas_TaxonomiaZonaId",
                table: "zonas");

            migrationBuilder.DropTable(
                name: "taxonomia_zona_puntos");

            migrationBuilder.DropTable(
                name: "taxonomia_puntos");

            migrationBuilder.DropTable(
                name: "taxonomia_zonas");

            migrationBuilder.DropIndex(
                name: "IX_zonas_AlmacenId_TaxonomiaZonaId",
                table: "zonas");

            migrationBuilder.DropIndex(
                name: "IX_zonas_TaxonomiaZonaId",
                table: "zonas");

            migrationBuilder.DropIndex(
                name: "IX_ubicaciones_TaxonomiaPuntoId",
                table: "ubicaciones");

            migrationBuilder.DropIndex(
                name: "IX_ubicaciones_ZonaId_TaxonomiaPuntoId",
                table: "ubicaciones");

            migrationBuilder.DropColumn(
                name: "TaxonomiaZonaId",
                table: "zonas");

            migrationBuilder.DropColumn(
                name: "TaxonomiaPuntoId",
                table: "ubicaciones");

            migrationBuilder.AddColumn<string>(
                name: "Nombre",
                table: "zonas",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Codigo",
                table: "ubicaciones",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_zonas_AlmacenId_Nombre",
                table: "zonas",
                columns: new[] { "AlmacenId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ubicaciones_ZonaId_Codigo",
                table: "ubicaciones",
                columns: new[] { "ZonaId", "Codigo" },
                unique: true);
        }
    }
}
