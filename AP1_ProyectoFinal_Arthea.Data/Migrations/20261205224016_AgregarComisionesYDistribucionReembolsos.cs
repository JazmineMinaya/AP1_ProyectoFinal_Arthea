using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AP1_ProyectoFinal_Arthea.Migrations;

/// <inheritdoc />
public partial class _20261205224016_AgregarComisionesYDistribucionReembolsos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "MontoReembolsoArthea",
            table: "ReembolsosDetalles",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "MontoReembolsoArtista",
            table: "ReembolsosDetalles",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "PorcentajeReembolso",
            table: "ReembolsosDetalles",
            type: "decimal(5,2)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "IngresoArtista",
            table: "PedidosDetalles",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "MontoComision",
            table: "PedidosDetalles",
            type: "decimal(18,2)",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "PorcentajeComision",
            table: "PedidosDetalles",
            type: "decimal(5,2)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "MontoReembolsoArthea",
            table: "ReembolsosDetalles");

        migrationBuilder.DropColumn(
            name: "MontoReembolsoArtista",
            table: "ReembolsosDetalles");

        migrationBuilder.DropColumn(
            name: "PorcentajeReembolso",
            table: "ReembolsosDetalles");

        migrationBuilder.DropColumn(
            name: "IngresoArtista",
            table: "PedidosDetalles");

        migrationBuilder.DropColumn(
            name: "MontoComision",
            table: "PedidosDetalles");

        migrationBuilder.DropColumn(
            name: "PorcentajeComision",
            table: "PedidosDetalles");
    }
}
