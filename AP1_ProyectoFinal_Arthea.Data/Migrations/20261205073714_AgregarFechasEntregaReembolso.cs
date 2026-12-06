using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AP1_ProyectoFinal_Arthea.Migrations;

/// <inheritdoc />
public partial class _20261205073714_AgregarFechasEntregaReembolso : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "FechaLimiteReembolso",
            table: "PedidosDetalles",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "FechaPrevistaLlegada",
            table: "PedidosDetalles",
            type: "datetime2",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FechaLimiteReembolso",
            table: "PedidosDetalles");

        migrationBuilder.DropColumn(
            name: "FechaPrevistaLlegada",
            table: "PedidosDetalles");
    }
}
