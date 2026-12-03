using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AP1_ProyectoFinal_Arthea.Migrations;

/// <inheritdoc />
public partial class _20261203125349_AgregarCalificaciones : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Calificaciones",
            columns: table => new
            {
                CalificacionId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ClienteId = table.Column<int>(type: "int", nullable: false),
                ArtistaId = table.Column<int>(type: "int", nullable: false),
                ObraId = table.Column<int>(type: "int", nullable: true),
                PortafolioId = table.Column<int>(type: "int", nullable: true),
                ServicioId = table.Column<int>(type: "int", nullable: true),
                PedidoId = table.Column<int>(type: "int", nullable: true),
                Puntuacion = table.Column<int>(type: "int", nullable: false),
                Comentario = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Calificaciones", x => x.CalificacionId);
                table.ForeignKey(
                    name: "FK_Calificaciones_Artistas_ArtistaId",
                    column: x => x.ArtistaId,
                    principalTable: "Artistas",
                    principalColumn: "ArtistaId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Calificaciones_Clientes_ClienteId",
                    column: x => x.ClienteId,
                    principalTable: "Clientes",
                    principalColumn: "ClienteId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Calificaciones_Obras_ObraId",
                    column: x => x.ObraId,
                    principalTable: "Obras",
                    principalColumn: "ObraId");
                table.ForeignKey(
                    name: "FK_Calificaciones_Pedidos_PedidoId",
                    column: x => x.PedidoId,
                    principalTable: "Pedidos",
                    principalColumn: "PedidoId");
                table.ForeignKey(
                    name: "FK_Calificaciones_Portafolios_PortafolioId",
                    column: x => x.PortafolioId,
                    principalTable: "Portafolios",
                    principalColumn: "PortafolioId");
                table.ForeignKey(
                    name: "FK_Calificaciones_Servicios_ServicioId",
                    column: x => x.ServicioId,
                    principalTable: "Servicios",
                    principalColumn: "ServicioId");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_ArtistaId",
            table: "Calificaciones",
            column: "ArtistaId");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_ClienteId",
            table: "Calificaciones",
            column: "ClienteId");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_ObraId",
            table: "Calificaciones",
            column: "ObraId");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_PedidoId",
            table: "Calificaciones",
            column: "PedidoId");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_PortafolioId",
            table: "Calificaciones",
            column: "PortafolioId");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_ServicioId",
            table: "Calificaciones",
            column: "ServicioId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Calificaciones");
    }
}
