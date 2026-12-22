using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BovedaWMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Incidencias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "incidencias",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    empresa_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pedido_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    resolucion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    creada_por = table.Column<Guid>(type: "uuid", nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    resuelto_por = table.Column<Guid>(type: "uuid", nullable: true),
                    resuelto_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cerrado_por = table.Column<Guid>(type: "uuid", nullable: true),
                    cerrado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_incidencias", x => x.id);
                    table.CheckConstraint("ck_incidencias_estado", "\"Estado\" IN ('abierta', 'resuelta', 'cerrada')");
                    table.ForeignKey(
                        name: "FK_incidencias_empresas_empresa_id",
                        column: x => x.empresa_id,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_incidencias_pedidos_pedido_id",
                        column: x => x.pedido_id,
                        principalTable: "pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_incidencias_usuarios_cerrado_por",
                        column: x => x.cerrado_por,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_incidencias_usuarios_creada_por",
                        column: x => x.creada_por,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_incidencias_usuarios_resuelto_por",
                        column: x => x.resuelto_por,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_incidencias_cerrado_por",
                table: "incidencias",
                column: "cerrado_por");

            migrationBuilder.CreateIndex(
                name: "IX_incidencias_creada_por",
                table: "incidencias",
                column: "creada_por");

            migrationBuilder.CreateIndex(
                name: "IX_incidencias_empresa_id",
                table: "incidencias",
                column: "empresa_id");

            migrationBuilder.CreateIndex(
                name: "IX_incidencias_pedido_id_creado_en",
                table: "incidencias",
                columns: new[] { "pedido_id", "creado_en" });

            migrationBuilder.CreateIndex(
                name: "IX_incidencias_resuelto_por",
                table: "incidencias",
                column: "resuelto_por");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "incidencias");
        }
    }
}
