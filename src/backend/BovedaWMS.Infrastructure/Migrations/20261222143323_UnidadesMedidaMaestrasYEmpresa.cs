using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BovedaWMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UnidadesMedidaMaestrasYEmpresa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnidadMedida",
                table: "productos");

            migrationBuilder.AddColumn<Guid>(
                name: "UnidadMedidaId",
                table: "productos",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "unidades_medida",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    AdmiteDecimales = table.Column<bool>(type: "boolean", nullable: false),
                    DecimalesSugeridos = table.Column<int>(type: "integer", nullable: false),
                    CantidadMinimaSugerida = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    IncrementoSugerido = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActualizadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_unidades_medida", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "empresa_unidades_medida",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnidadMedidaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decimales = table.Column<int>(type: "integer", nullable: false),
                    CantidadMinima = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Incremento = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActualizadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_empresa_unidades_medida", x => x.Id);
                    table.ForeignKey(
                        name: "FK_empresa_unidades_medida_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_empresa_unidades_medida_unidades_medida_UnidadMedidaId",
                        column: x => x.UnidadMedidaId,
                        principalTable: "unidades_medida",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_productos_UnidadMedidaId",
                table: "productos",
                column: "UnidadMedidaId");

            migrationBuilder.CreateIndex(
                name: "IX_empresa_unidades_medida_EmpresaId_UnidadMedidaId",
                table: "empresa_unidades_medida",
                columns: new[] { "EmpresaId", "UnidadMedidaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_empresa_unidades_medida_UnidadMedidaId",
                table: "empresa_unidades_medida",
                column: "UnidadMedidaId");

            migrationBuilder.CreateIndex(
                name: "IX_unidades_medida_Codigo",
                table: "unidades_medida",
                column: "Codigo",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_productos_unidades_medida_UnidadMedidaId",
                table: "productos",
                column: "UnidadMedidaId",
                principalTable: "unidades_medida",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_productos_unidades_medida_UnidadMedidaId",
                table: "productos");

            migrationBuilder.DropTable(
                name: "empresa_unidades_medida");

            migrationBuilder.DropTable(
                name: "unidades_medida");

            migrationBuilder.DropIndex(
                name: "IX_productos_UnidadMedidaId",
                table: "productos");

            migrationBuilder.DropColumn(
                name: "UnidadMedidaId",
                table: "productos");

            migrationBuilder.AddColumn<string>(
                name: "UnidadMedida",
                table: "productos",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");
        }
    }
}
