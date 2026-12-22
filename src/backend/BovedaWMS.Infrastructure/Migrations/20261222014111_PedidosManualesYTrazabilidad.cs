using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BovedaWMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PedidosManualesYTrazabilidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "clientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Telefono = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Direccion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActualizadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clientes", x => x.Id);
                    table.CheckConstraint("ck_clientes_tipo", "\"Tipo\" IN ('persona', 'empresa')");
                    table.ForeignKey(
                        name: "FK_clientes_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pedidos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    AlmacenId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClienteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Numero = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Estado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DireccionEntrega = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    VentanaEntregaInicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VentanaEntregaFin = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notas = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    MotivoCancelacion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreadoPorId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActualizadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pedidos", x => x.Id);
                    table.CheckConstraint("ck_pedidos_estado", "\"Estado\" IN ('Registrado', 'Validado', 'En preparación', 'Preparado', 'Asignado a transportista', 'Recogido', 'En ruta', 'Entregado', 'Cancelado', 'Devuelto')");
                    table.CheckConstraint("ck_pedidos_ventana", "\"VentanaEntregaInicio\" IS NULL OR \"VentanaEntregaFin\" IS NULL OR \"VentanaEntregaFin\" >= \"VentanaEntregaInicio\"");
                    table.ForeignKey(
                        name: "FK_pedidos_almacenes_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "almacenes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pedidos_clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pedidos_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pedidos_usuarios_CreadoPorId",
                        column: x => x.CreadoPorId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "eventos_trazabilidad",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    PedidoId = table.Column<Guid>(type: "uuid", nullable: false),
                    EstadoAnterior = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    EstadoNuevo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorRol = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Nota = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eventos_trazabilidad", x => x.Id);
                    table.ForeignKey(
                        name: "FK_eventos_trazabilidad_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_eventos_trazabilidad_pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_eventos_trazabilidad_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pedido_lineas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PedidoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cantidad = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pedido_lineas", x => x.Id);
                    table.CheckConstraint("ck_pedido_lineas_cantidad", "\"Cantidad\" > 0");
                    table.ForeignKey(
                        name: "FK_pedido_lineas_pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pedido_lineas_productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_clientes_EmpresaId",
                table: "clientes",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_eventos_trazabilidad_EmpresaId",
                table: "eventos_trazabilidad",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_eventos_trazabilidad_PedidoId_CreadoEn",
                table: "eventos_trazabilidad",
                columns: new[] { "PedidoId", "CreadoEn" });

            migrationBuilder.CreateIndex(
                name: "IX_eventos_trazabilidad_UsuarioId",
                table: "eventos_trazabilidad",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_pedido_lineas_PedidoId_ProductoId",
                table: "pedido_lineas",
                columns: new[] { "PedidoId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pedido_lineas_ProductoId",
                table: "pedido_lineas",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_AlmacenId",
                table: "pedidos",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_ClienteId",
                table: "pedidos",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_CreadoPorId",
                table: "pedidos",
                column: "CreadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_EmpresaId_Numero",
                table: "pedidos",
                columns: new[] { "EmpresaId", "Numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "eventos_trazabilidad");

            migrationBuilder.DropTable(
                name: "pedido_lineas");

            migrationBuilder.DropTable(
                name: "pedidos");

            migrationBuilder.DropTable(
                name: "clientes");
        }
    }
}
