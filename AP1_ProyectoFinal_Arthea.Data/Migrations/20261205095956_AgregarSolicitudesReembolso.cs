using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AP1_ProyectoFinal_Arthea.Migrations;

/// <inheritdoc />
public partial class _20261205095956_AgregarSolicitudesReembolso : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Reembolsos",
            columns: table => new
            {
                ReembolsoId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PedidoId = table.Column<int>(type: "int", nullable: false),
                ClienteId = table.Column<int>(type: "int", nullable: false),
                Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                Motivo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                MontoSolicitado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                MontoAprobado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Estado = table.Column<string>(type: "nvarchar(max)", nullable: false),
                FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                FechaReembolso = table.Column<DateTime>(type: "datetime2", nullable: true),
                ObservacionesAdministrador = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                AdministradorUsuarioId = table.Column<string>(type: "nvarchar(450)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reembolsos", x => x.ReembolsoId);
                table.ForeignKey(
                    name: "FK_Reembolsos_AspNetUsers_AdministradorUsuarioId",
                    column: x => x.AdministradorUsuarioId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reembolsos_Clientes_ClienteId",
                    column: x => x.ClienteId,
                    principalTable: "Clientes",
                    principalColumn: "ClienteId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reembolsos_Pedidos_PedidoId",
                    column: x => x.PedidoId,
                    principalTable: "Pedidos",
                    principalColumn: "PedidoId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ReembolsosDetalles",
            columns: table => new
            {
                ReembolsoDetalleId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ReembolsoId = table.Column<int>(type: "int", nullable: false),
                DetalleId = table.Column<int>(type: "int", nullable: false),
                MontoSolicitado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                MontoAprobado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Estado = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReembolsosDetalles", x => x.ReembolsoDetalleId);
                table.ForeignKey(
                    name: "FK_ReembolsosDetalles_PedidosDetalles_DetalleId",
                    column: x => x.DetalleId,
                    principalTable: "PedidosDetalles",
                    principalColumn: "DetalleId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ReembolsosDetalles_Reembolsos_ReembolsoId",
                    column: x => x.ReembolsoId,
                    principalTable: "Reembolsos",
                    principalColumn: "ReembolsoId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ReembolsosEvidencias",
            columns: table => new
            {
                EvidenciaId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ReembolsoId = table.Column<int>(type: "int", nullable: false),
                Imagen = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReembolsosEvidencias", x => x.EvidenciaId);
                table.ForeignKey(
                    name: "FK_ReembolsosEvidencias_Reembolsos_ReembolsoId",
                    column: x => x.ReembolsoId,
                    principalTable: "Reembolsos",
                    principalColumn: "ReembolsoId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Reembolsos_AdministradorUsuarioId",
            table: "Reembolsos",
            column: "AdministradorUsuarioId");

        migrationBuilder.CreateIndex(
            name: "IX_Reembolsos_ClienteId",
            table: "Reembolsos",
            column: "ClienteId");

        migrationBuilder.CreateIndex(
            name: "IX_Reembolsos_PedidoId",
            table: "Reembolsos",
            column: "PedidoId");

        migrationBuilder.CreateIndex(
            name: "IX_ReembolsosDetalles_DetalleId",
            table: "ReembolsosDetalles",
            column: "DetalleId");

        migrationBuilder.CreateIndex(
            name: "IX_ReembolsosDetalles_ReembolsoId_DetalleId",
            table: "ReembolsosDetalles",
            columns: new[] { "ReembolsoId", "DetalleId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ReembolsosEvidencias_ReembolsoId",
            table: "ReembolsosEvidencias",
            column: "ReembolsoId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ReembolsosDetalles");

        migrationBuilder.DropTable(
            name: "ReembolsosEvidencias");

        migrationBuilder.DropTable(
            name: "Reembolsos");
    }
}
