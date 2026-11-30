using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AP1_ProyectoFinal_Arthea.Migrations;

/// <inheritdoc />
public partial class _20261130162855_AgregarNotificaciones : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Notificaciones",
            columns: table => new
            {
                NotificacionId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UsuarioId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Titulo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Mensaje = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                Leida = table.Column<bool>(type: "bit", nullable: false),
                PedidoId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notificaciones", x => x.NotificacionId);
                table.ForeignKey(
                    name: "FK_Notificaciones_AspNetUsers_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Notificaciones_UsuarioId",
            table: "Notificaciones",
            column: "UsuarioId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Notificaciones");
    }
}
