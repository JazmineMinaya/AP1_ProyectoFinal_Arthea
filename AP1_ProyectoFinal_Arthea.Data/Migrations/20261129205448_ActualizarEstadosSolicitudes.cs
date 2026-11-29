using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AP1_ProyectoFinal_Arthea.Migrations;

/// <inheritdoc />
public partial class _20261129205448_ActualizarEstadosSolicitudes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "EstadoAprobacion",
            table: "PedidosDetalles",
            newName: "Estado");

        migrationBuilder.AddColumn<DateTime>(
            name: "FechaCompletado",
            table: "PedidosDetalles",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "FechaEntrega",
            table: "PedidosDetalles",
            type: "datetime2",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FechaCompletado",
            table: "PedidosDetalles");

        migrationBuilder.DropColumn(
            name: "FechaEntrega",
            table: "PedidosDetalles");

        migrationBuilder.RenameColumn(
            name: "Estado",
            table: "PedidosDetalles",
            newName: "EstadoAprobacion");
    }
}
