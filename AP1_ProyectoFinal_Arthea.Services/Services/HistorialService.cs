using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using Aplicada1.Core;
using AP1_ProyectoFinal_Arthea.Data.DTOs;

namespace AP1_ProyectoFinal_Arthea.Services;

public class HistorialService(
    IDbContextFactory<Contexto> contextFactory
) : IServiceResult<Pedidos, int>
{
    public async Task<Result> Guardar(Pedidos pedido)
    {
        return Result.Success(false);
    }

    public async Task<Result<Pedidos?>> Buscar(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Pedidos
            .AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Obra)
                .ThenInclude(o => o!.Artista)
                .ThenInclude(a => a!.Usuario)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Servicio)
                .ThenInclude(s => s!.Artista)
                .ThenInclude(a => a!.Usuario)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId &&
                (p.Estado == "Completado" || p.Estado == "Cancelado" || p.EstadoPago == "Reembolsado"));
    }

    public async Task<Result<Pedidos?>> Buscar(int pedidoId, string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Pedidos
            .AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Obra)
                .ThenInclude(o => o!.Artista)
                .ThenInclude(a => a!.Usuario)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Servicio)
                .ThenInclude(s => s!.Artista)
                .ThenInclude(a => a!.Usuario)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId &&
                p.UsuarioId == usuarioId &&
                (p.Estado == "Completado" || p.Estado == "Cancelado" || p.EstadoPago == "Reembolsado"));
    }

    public async Task<Result<List<Pedidos>>> GetList(Expression<Func<Pedidos, bool>> criterio)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Pedidos
            .AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Obra)
                .ThenInclude(o => o!.Artista)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Servicio)
                .ThenInclude(s => s!.Artista)
            .Where(p => p.Estado == "Completado" || p.Estado == "Cancelado" || p.EstadoPago == "Reembolsado")
            .Where(criterio)
            .OrderByDescending(p => p.Fecha)
            .ThenByDescending(p => p.PedidoId)
            .ToListAsync();
    }

    public async Task<Result> Eliminar(int pedidoId)
    {
        return Result.Success(false);
    }

    public async Task<List<VentaArtista>> GetVentasArtista(string usuarioId)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            return new();

        var resultado = await GetList(p => p.FechaConfirmacion != null && p.Estado != "Carrito"
            && (p.EstadoPago == "Pagado" || p.EstadoPago == "Reembolsado")
            && p.PedidosDetalle.Any(d => (d.Obra != null && d.Obra.Artista != null && d.Obra.Artista.UsuarioId == usuarioId)
            || (d.Servicio != null && d.Servicio.Artista != null && d.Servicio.Artista.UsuarioId == usuarioId)));

        return (resultado.Value ?? new())
            .SelectMany(p => p.PedidosDetalle
                .Where(d => d.Estado != "Rechazado" && d.Estado != "Vencido" && d.Estado != "Pendiente"
                    && (d.Estado == "Completado" || p.Estado == "Cancelado" || p.EstadoPago == "Reembolsado")
                    && ((d.Obra != null && d.Obra.Artista?.UsuarioId == usuarioId)
                    || (d.Servicio != null && d.Servicio.Artista?.UsuarioId == usuarioId)))
                .Select(d => new VentaArtista
                {
                    PedidoId = p.PedidoId,
                    DetalleId = d.DetalleId,
                    Comprador = p.Usuario != null ? $"{p.Usuario.Nombres} {p.Usuario.Apellidos}" : "No disponible",
                    Fecha = p.Fecha,
                    Articulo = d.ObraId.HasValue ? d.Obra?.Titulo ?? "Obra no disponible" : d.Servicio?.Nombre ?? "Servicio no disponible",
                    Tipo = d.ObraId.HasValue ? "Obra" : "Servicio",
                    Cantidad = d.Cantidad,
                    Precio = Convert.ToDecimal(d.Precio),
                    Subtotal = Convert.ToDecimal(d.Subtotal),
                    Estado = p.EstadoPago == "Reembolsado" ? "Reembolsado" : p.Estado == "Cancelado" ? "Cancelado" : d.Estado,
                    EstadoPedido = p.Estado,
                    EstadoPago = p.EstadoPago,
                    Factura = p.Factura?.NumeroFactura,
                    FechaFactura = p.Factura?.Fecha,
                    EstadoFactura = p.Factura?.Estado,
                    FechaPago = p.FechaPago,
                    FechaEntrega = d.FechaEntrega,
                    FechaPrevistaLlegada = d.FechaPrevistaLlegada,
                    FechaLimiteReembolso = d.FechaLimiteReembolso,
                    FechaCompletado = d.FechaCompletado
                }))
            .OrderByDescending(v => v.Fecha)
            .ThenByDescending(v => v.PedidoId)
            .ToList();
    }
}
