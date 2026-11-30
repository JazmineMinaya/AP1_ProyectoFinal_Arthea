using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using Microsoft.EntityFrameworkCore;

namespace AP1_ProyectoFinal_Arthea.Services;

public class NotificacionesService(
    IDbContextFactory<Contexto> contextFactory,
    INotificacionesTiempoReal tiempoReal)
{
    public async Task Enviar(string? usuarioId, string titulo, string mensaje, int? pedidoId = null)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            return;

        await using var contexto = await contextFactory.CreateDbContextAsync();

        var notificacion = new Notificaciones
        {
            UsuarioId = usuarioId,
            Titulo = titulo,
            Mensaje = mensaje,
            Fecha = DateTime.Now,
            Leida = false,
            PedidoId = pedidoId
        };

        contexto.Notificaciones.Add(notificacion);

        if (await contexto.SaveChangesAsync() > 0)
        {
            try
            {
                await tiempoReal.Enviar(usuarioId);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }
    }

    public async Task<List<Notificaciones>> GetList(string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Notificaciones
            .AsNoTracking()
            .Where(n => n.UsuarioId == usuarioId)
            .OrderByDescending(n => n.Fecha)
            .ToListAsync();
    }

    public async Task<int> ContarNoLeidas(string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Notificaciones
            .CountAsync(n => n.UsuarioId == usuarioId && !n.Leida);
    }

    public async Task<bool> MarcarLeida(int notificacionId, string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var notificacion = await contexto.Notificaciones
            .FirstOrDefaultAsync(n => n.NotificacionId == notificacionId && n.UsuarioId == usuarioId);

        if (notificacion == null)
            return false;

        notificacion.Leida = true;

        await contexto.SaveChangesAsync();

        return true;
    }

    public async Task MarcarTodasLeidas(string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var notificaciones = await contexto.Notificaciones
            .Where(n => n.UsuarioId == usuarioId && !n.Leida)
            .ToListAsync();

        foreach (var notificacion in notificaciones)
        {
            notificacion.Leida = true;
        }

        await contexto.SaveChangesAsync();
    }
}
