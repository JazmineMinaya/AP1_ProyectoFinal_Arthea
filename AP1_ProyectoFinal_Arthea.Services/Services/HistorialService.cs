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

        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedidos = await contexto.Pedidos
            .AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .Include(p => p.PedidosDetalle).ThenInclude(d => d.Obra).ThenInclude(o => o!.Artista)
            .Include(p => p.PedidosDetalle).ThenInclude(d => d.Servicio).ThenInclude(s => s!.Artista)
            .Where(p => p.FechaConfirmacion != null && p.Estado != "Carrito"
                && (p.EstadoPago == "Pagado" || p.EstadoPago == "Reembolsado")
                && p.PedidosDetalle.Any(d => (d.Obra != null && d.Obra.Artista != null && d.Obra.Artista.UsuarioId == usuarioId)
                || (d.Servicio != null && d.Servicio.Artista != null && d.Servicio.Artista.UsuarioId == usuarioId)))
            .ToListAsync();

        var reembolsos = await contexto.Reembolsos
            .AsNoTracking()
            .Include(r => r.ReembolsosDetalle)
            .Where(r => r.Estado == "Reembolsado" && r.FechaReembolso != null)
            .SelectMany(r => r.ReembolsosDetalle)
            .Where(d => d.Estado == "Reembolsado"
                && d.Detalle != null
                && ((d.Detalle.Obra != null && d.Detalle.Obra.Artista != null && d.Detalle.Obra.Artista.UsuarioId == usuarioId)
                || (d.Detalle.Servicio != null && d.Detalle.Servicio.Artista != null && d.Detalle.Servicio.Artista.UsuarioId == usuarioId)))
            .ToListAsync();

        var cargos = await contexto.MovimientosArtistas
            .AsNoTracking()
            .Where(m => m.Artista != null && m.Artista.UsuarioId == usuarioId && m.Tipo == "Cargo")
            .Include(m => m.ReembolsoDetalle)
            .ToListAsync();

        var ventas = new List<VentaArtista>();

        foreach (var pedido in pedidos)
        {
            foreach (var detalle in pedido.PedidosDetalle)
            {
                if (detalle.Estado == "Rechazado" || detalle.Estado == "Vencido" || detalle.Estado == "Pendiente")
                    continue;

                if (detalle.Obra?.Artista?.UsuarioId != usuarioId && detalle.Servicio?.Artista?.UsuarioId != usuarioId)
                    continue;

                var montoReembolsado = reembolsos.Where(r => r.DetalleId == detalle.DetalleId).Sum(r => r.MontoAprobado);

                if (detalle.Estado != "Completado" && detalle.Estado != "Reembolsado" && pedido.Estado != "Cancelado" && pedido.EstadoPago != "Reembolsado" && montoReembolsado == 0m)
                    continue;

                var cargoReembolso = cargos.Where(m => m.ReembolsoDetalle?.DetalleId == detalle.DetalleId).Sum(m => m.Monto);
                var subtotal = Math.Round(Convert.ToDecimal(detalle.Precio) * detalle.Cantidad, 2, MidpointRounding.AwayFromZero);

                ventas.Add(new VentaArtista
                {
                    PedidoId = pedido.PedidoId,
                    DetalleId = detalle.DetalleId,
                    Comprador = pedido.Usuario != null ? $"{pedido.Usuario.Nombres} {pedido.Usuario.Apellidos}" : "No disponible",
                    Fecha = pedido.Fecha,
                    Articulo = detalle.ObraId.HasValue ? detalle.Obra?.Titulo ?? "Obra no disponible" : detalle.Servicio?.Nombre ?? "Servicio no disponible",
                    Tipo = detalle.ObraId.HasValue ? "Obra" : "Servicio",
                    Cantidad = detalle.Cantidad,
                    Precio = Convert.ToDecimal(detalle.Precio),
                    Subtotal = subtotal,
                    PorcentajeComision = detalle.PorcentajeComision,
                    MontoComision = detalle.MontoComision,
                    IngresoArtista = detalle.IngresoArtista,
                    MontoReembolsado = montoReembolsado,
                    CargoReembolso = cargoReembolso,
                    IngresoNeto = detalle.IngresoArtista.HasValue && detalle.MontoComision.HasValue && detalle.PorcentajeComision.HasValue ? detalle.IngresoArtista.Value - cargoReembolso : null,
                    Estado = pedido.Estado == "Cancelado" ? "Cancelado" : detalle.Estado,
                    EstadoPedido = pedido.Estado,
                    EstadoPago = montoReembolsado >= subtotal && subtotal > 0 ? "Reembolsado" : montoReembolsado > 0 ? "ReembolsadoParcialmente" : pedido.EstadoPago,
                    Factura = pedido.Factura?.NumeroFactura,
                    FechaFactura = pedido.Factura?.Fecha,
                    EstadoFactura = pedido.Factura?.Estado,
                    FechaPago = pedido.FechaPago,
                    FechaEntrega = detalle.FechaEntrega,
                    FechaPrevistaLlegada = detalle.FechaPrevistaLlegada,
                    FechaLimiteReembolso = detalle.FechaLimiteReembolso,
                    FechaCompletado = detalle.FechaCompletado
                });
            }
        }

        return ventas.OrderByDescending(v => v.Fecha).ThenByDescending(v => v.PedidoId).ToList();
    }
}
