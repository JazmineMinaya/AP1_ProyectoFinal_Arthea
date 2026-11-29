using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using Aplicada1.Core;

namespace AP1_ProyectoFinal_Arthea.Services;

public class HistorialService(IDbContextFactory<Contexto> contextFactory) : IServiceResult<Pedidos, int>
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
            .Include(p => p.PedidosDetalle).ThenInclude(d => d.Obra)
            .Include(p => p.PedidosDetalle).ThenInclude(d => d.Servicio)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId && (p.EstadoPago == "Pagado" || p.EstadoPago == "Reembolsado" || p.Estado == "Cancelado" || p.Estado == "Completado"));
    }

    public async Task<Result<Pedidos?>> Buscar(int pedidoId, string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Pedidos
            .AsNoTracking()
            .Include(p => p.Usuario)
            .Include(p => p.Factura)
            .Include(p => p.PedidosDetalle).ThenInclude(d => d.Obra)
            .Include(p => p.PedidosDetalle).ThenInclude(d => d.Servicio)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId && p.UsuarioId == usuarioId && (p.EstadoPago == "Pagado" || p.EstadoPago == "Reembolsado" || p.Estado == "Cancelado" || p.Estado == "Completado"));
    }

    public async Task<Result<List<Pedidos>>> GetList(Expression<Func<Pedidos, bool>> criterio)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Pedidos
            .AsNoTracking()
            .Include(p => p.Factura)
            .Include(p => p.PedidosDetalle).ThenInclude(d => d.Obra)
            .Include(p => p.PedidosDetalle).ThenInclude(d => d.Servicio)
            .Where(p => p.EstadoPago == "Pagado" || p.EstadoPago == "Reembolsado" || p.Estado == "Cancelado" || p.Estado == "Completado")
            .Where(criterio)
            .OrderByDescending(p => p.Fecha)
            .ThenByDescending(p => p.PedidoId)
            .ToListAsync();
    }

    public async Task<Result> Eliminar(int pedidoId)
    {
        return Result.Success(false);
    }
}
