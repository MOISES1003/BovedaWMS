using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BovedaWMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SesionDeslizante : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sesiones_refresco");

            migrationBuilder.AddColumn<int>(
                name: "MinutosInactividadSesion",
                table: "empresas",
                type: "integer",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.CreateTable(
                name: "sesiones_usuario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UltimaActividadEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiraEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevocadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevocadoMotivo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sesiones_usuario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sesiones_usuario_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sesiones_token",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SesionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    EmitidoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiraEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sesiones_token", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sesiones_token_sesiones_usuario_SesionId",
                        column: x => x.SesionId,
                        principalTable: "sesiones_usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sesiones_token_SesionId_EmitidoEn",
                table: "sesiones_token",
                columns: new[] { "SesionId", "EmitidoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_sesiones_token_TokenHash",
                table: "sesiones_token",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sesiones_usuario_UsuarioId",
                table: "sesiones_usuario",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_sesiones_usuario_UsuarioId_RevocadoEn",
                table: "sesiones_usuario",
                columns: new[] { "UsuarioId", "RevocadoEn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sesiones_token");

            migrationBuilder.DropTable(
                name: "sesiones_usuario");

            migrationBuilder.DropColumn(
                name: "MinutosInactividadSesion",
                table: "empresas");

            migrationBuilder.CreateTable(
                name: "sesiones_refresco",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReemplazadoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiraEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevocadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sesiones_refresco", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sesiones_refresco_sesiones_refresco_ReemplazadoPorId",
                        column: x => x.ReemplazadoPorId,
                        principalTable: "sesiones_refresco",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sesiones_refresco_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sesiones_refresco_ReemplazadoPorId",
                table: "sesiones_refresco",
                column: "ReemplazadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_sesiones_refresco_TokenHash",
                table: "sesiones_refresco",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sesiones_refresco_UsuarioId",
                table: "sesiones_refresco",
                column: "UsuarioId");
        }
    }
}
