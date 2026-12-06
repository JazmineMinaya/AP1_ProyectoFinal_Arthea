using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using Aplicada1.Core;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace AP1_ProyectoFinal_Arthea.Services;

public record ResumenValoracion(double Promedio, int Total);

public class CalificacionesService(
    IDbContextFactory<Contexto> contextFactory
) : IServiceResult<Calificaciones, int>
{
    public async Task<Result> Guardar(Calificaciones calificacion)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var existente = await contexto.Calificaciones.FirstOrDefaultAsync(c =>
            c.ClienteId == calificacion.ClienteId &&
            c.ObraId == calificacion.ObraId &&
            c.PortafolioId == calificacion.PortafolioId &&
            c.ServicioId == calificacion.ServicioId &&
            c.PedidoId == calificacion.PedidoId);

        if (existente is null)
        {
            calificacion.Fecha = DateTime.Now;
            contexto.Calificaciones.Add(calificacion);
        }
        else
        {
            existente.Puntuacion = calificacion.Puntuacion;
            existente.Comentario = calificacion.Comentario;
            existente.Fecha = DateTime.Now;
        }

        var guardado = await contexto.SaveChangesAsync() > 0;
        return Result.Success(guardado);
    }

    public async Task<Result<Calificaciones?>> Buscar(int calificacionId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        return await contexto.Calificaciones
            .Include(c => c.Cliente).ThenInclude(cl => cl!.Usuario)
            .Include(c => c.Artista).ThenInclude(a => a!.Usuario)
            .FirstOrDefaultAsync(c => c.CalificacionId == calificacionId);
    }

    public async Task<Result> Eliminar(int calificacionId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        var eliminado = await contexto.Calificaciones
            .Where(c => c.CalificacionId == calificacionId)
            .ExecuteDeleteAsync() > 0;

        return Result.Success(eliminado);
    }

    public async Task<Result<List<Calificaciones>>> GetList(Expression<Func<Calificaciones, bool>> criterio)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        return await contexto.Calificaciones
            .Include(c => c.Cliente).ThenInclude(cl => cl!.Usuario)
            .Include(c => c.Artista).ThenInclude(a => a!.Usuario)
            .Where(criterio)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosObras()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        return await contexto.Calificaciones
            .Where(c => c.ObraId.HasValue)
            .GroupBy(c => c.ObraId!.Value)
            .ToDictionaryAsync(
                g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosPortafolios()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        return await contexto.Calificaciones
            .Where(c => c.PortafolioId.HasValue)
            .GroupBy(c => c.PortafolioId!.Value)
            .ToDictionaryAsync(
                g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosServicios()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        return await contexto.Calificaciones
            .Where(c => c.ServicioId.HasValue)
            .GroupBy(c => c.ServicioId!.Value)
            .ToDictionaryAsync(
                g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosArtistas()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        return await contexto.Calificaciones
            .GroupBy(c => c.ArtistaId)
            .ToDictionaryAsync(
                g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }
}
