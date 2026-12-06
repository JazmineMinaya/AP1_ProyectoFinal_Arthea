using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AP1_ProyectoFinal_Arthea.Migrations;

/// <inheritdoc />
public partial class _20261206010656_AgregarRestriccionesCalificaciones : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Calificaciones_ClienteId",
            table: "Calificaciones");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_ClienteId_ObraId",
            table: "Calificaciones",
            columns: new[] { "ClienteId", "ObraId" },
            unique: true,
            filter: "[ObraId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_ClienteId_PortafolioId",
            table: "Calificaciones",
            columns: new[] { "ClienteId", "PortafolioId" },
            unique: true,
            filter: "[PortafolioId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_ClienteId_ServicioId_PedidoId",
            table: "Calificaciones",
            columns: new[] { "ClienteId", "ServicioId", "PedidoId" },
            unique: true,
            filter: "[ServicioId] IS NOT NULL AND [PedidoId] IS NOT NULL");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Calificaciones_Puntuacion",
            table: "Calificaciones",
            sql: "[Puntuacion] BETWEEN 1 AND 5");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Calificaciones_Tipo",
            table: "Calificaciones",
            sql: "([ObraId] IS NOT NULL AND [PortafolioId] IS NULL AND [ServicioId] IS NULL AND [PedidoId] IS NULL) OR ([ObraId] IS NULL AND [PortafolioId] IS NOT NULL AND [ServicioId] IS NULL AND [PedidoId] IS NULL) OR ([ObraId] IS NULL AND [PortafolioId] IS NULL AND [ServicioId] IS NOT NULL AND [PedidoId] IS NOT NULL) OR ([ObraId] IS NULL AND [PortafolioId] IS NULL AND [ServicioId] IS NULL AND [PedidoId] IS NOT NULL)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Calificaciones_ClienteId_ObraId",
            table: "Calificaciones");

        migrationBuilder.DropIndex(
            name: "IX_Calificaciones_ClienteId_PortafolioId",
            table: "Calificaciones");

        migrationBuilder.DropIndex(
            name: "IX_Calificaciones_ClienteId_ServicioId_PedidoId",
            table: "Calificaciones");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Calificaciones_Puntuacion",
            table: "Calificaciones");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Calificaciones_Tipo",
            table: "Calificaciones");

        migrationBuilder.CreateIndex(
            name: "IX_Calificaciones_ClienteId",
            table: "Calificaciones",
            column: "ClienteId");
    }
}
