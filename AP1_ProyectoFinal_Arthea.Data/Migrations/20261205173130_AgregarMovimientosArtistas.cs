using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AP1_ProyectoFinal_Arthea.Migrations;

/// <inheritdoc />
public partial class _20261205173130_AgregarMovimientosArtistas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MovimientosArtistas",
            columns: table => new
            {
                MovimientoId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ArtistaId = table.Column<int>(type: "int", nullable: false),
                ReembolsoDetalleId = table.Column<int>(type: "int", nullable: false),
                Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                Tipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Concepto = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Monto = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MovimientosArtistas", x => x.MovimientoId);
                table.ForeignKey(
                    name: "FK_MovimientosArtistas_Artistas_ArtistaId",
                    column: x => x.ArtistaId,
                    principalTable: "Artistas",
                    principalColumn: "ArtistaId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MovimientosArtistas_ReembolsosDetalles_ReembolsoDetalleId",
                    column: x => x.ReembolsoDetalleId,
                    principalTable: "ReembolsosDetalles",
                    principalColumn: "ReembolsoDetalleId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MovimientosArtistas_ArtistaId",
            table: "MovimientosArtistas",
            column: "ArtistaId");

        migrationBuilder.CreateIndex(
            name: "IX_MovimientosArtistas_ReembolsoDetalleId",
            table: "MovimientosArtistas",
            column: "ReembolsoDetalleId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MovimientosArtistas");
    }
}
