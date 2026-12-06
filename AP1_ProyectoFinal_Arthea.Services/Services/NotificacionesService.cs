using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using Aplicada1.Core;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace AP1_ProyectoFinal_Arthea.Services;

public class NotificacionesService(
    IDbContextFactory<Contexto> contextFactory,
    INotificacionesTiempoReal tiempoReal
) : IServiceResult<Notificaciones, int>
{
    public async Task<Result> Guardar(Notificaciones notificacion)
    {
        if (!await Existe(notificacion.NotificacionId))
            return Result.Success(await Insertar(notificacion));

        return Result.Success(await Modificar(notificacion));
    }

    private async Task<bool> Existe(int notificacionId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Notificaciones.AnyAsync(n => n.NotificacionId == notificacionId);
    }

    private async Task<bool> Insertar(Notificaciones notificacion)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        if (string.IsNullOrWhiteSpace(notificacion.UsuarioId) ||
            string.IsNullOrWhiteSpace(notificacion.Titulo) ||
            string.IsNullOrWhiteSpace(notificacion.Mensaje) ||
            notificacion.Titulo.Length > 100 ||
            notificacion.Mensaje.Length > 500)
            return false;

        if (!await contexto.Users.AnyAsync(u => u.Id == notificacion.UsuarioId))
            return false;

        notificacion.NotificacionId = 0;
        notificacion.Fecha = DateTime.Now;
        notificacion.Leida = false;
        notificacion.Usuario = null;

        contexto.Notificaciones.Add(notificacion);

        var guardado = await contexto.SaveChangesAsync() > 0;

        if (guardado)
            await ActualizarTiempoReal(notificacion.UsuarioId);

        return guardado;
    }

    private async Task<bool> Modificar(Notificaciones notificacion)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var notificacionInicial = await contexto.Notificaciones
            .FirstOrDefaultAsync(n => n.NotificacionId == notificacion.NotificacionId &&
                                      n.UsuarioId == notificacion.UsuarioId);

        if (notificacionInicial == null)
            return false;

        if (notificacionInicial.Leida == notificacion.Leida)
            return true;

        notificacionInicial.Leida = notificacion.Leida;

        await contexto.SaveChangesAsync();
        await ActualizarTiempoReal(notificacionInicial.UsuarioId);

        return true;
    }

    public async Task<Result<Notificaciones?>> Buscar(int notificacionId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Notificaciones.AsNoTracking()
            .FirstOrDefaultAsync(n => n.NotificacionId == notificacionId);
    }

    public async Task<Result> Eliminar(int notificacionId)
    {
        return Result.Success(false);
    }

    public async Task<Result<List<Notificaciones>>> GetList(Expression<Func<Notificaciones, bool>> criterio)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Notificaciones.AsNoTracking()
            .Where(criterio)
            .OrderByDescending(n => n.Fecha)
            .ThenByDescending(n => n.NotificacionId)
            .ToListAsync();
    }

    public async Task Enviar(string? usuarioId, string titulo, string mensaje, int? pedidoId = null)
    {
        if (string.IsNullOrWhiteSpace(usuarioId) || string.IsNullOrWhiteSpace(titulo) || string.IsNullOrWhiteSpace(mensaje))
            return;

        var notificacion = new Notificaciones
        {
            UsuarioId = usuarioId,
            Titulo = LimitarTexto(titulo, 100),
            Mensaje = LimitarTexto(mensaje, 500),
            Fecha = DateTime.Now,
            Leida = false,
            PedidoId = pedidoId
        };

        await Guardar(notificacion);
    }

    private string LimitarTexto(string texto, int longitud)
    {
        texto = texto.Trim();

        if (texto.Length <= longitud)
            return texto;

        return texto.Substring(0, longitud - 3) + "...";
    }

    public async Task<Result> EnviarNotificacionesLlegada()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var hoy = DateTime.Today;

        var detalles = await contexto.PedidosDetalles
            .Include(d => d.Pedido)
            .Include(d => d.Obra)
            .Include(d => d.Servicio)
            .Where(d => !d.NotificacionesLlegadaEnviadas &&
                        d.FechaPrevistaLlegada.HasValue &&
                        d.FechaPrevistaLlegada.Value <= hoy &&
                        d.FechaLimiteReembolso.HasValue &&
                        (d.Estado == "Entregado" || d.Estado == "Completado") &&
                        d.Pedido != null &&
                        d.Pedido.EstadoPago == "Pagado" &&
                        d.Pedido.Estado != "Cancelado" &&
                        d.Pedido.UsuarioId != null)
            .ToListAsync();

        var usuariosNotificados = new HashSet<string>();

        foreach (var detalle in detalles)
        {
            var usuarioId = detalle.Pedido!.UsuarioId;

            if (string.IsNullOrWhiteSpace(usuarioId) || !detalle.FechaPrevistaLlegada.HasValue || !detalle.FechaLimiteReembolso.HasValue)
                continue;

            var articulo = detalle.ObraId.HasValue
                ? detalle.Obra?.Titulo ?? "Obra de arte"
                : detalle.Servicio?.Nombre ?? "Servicio artístico";

            if (articulo.Length > 150)
                articulo = articulo.Substring(0, 150) + "...";

            if (detalle.Estado == "Entregado")
            {
                contexto.Notificaciones.Add(new Notificaciones
                {
                    UsuarioId = usuarioId,
                    PedidoId = detalle.PedidoId,
                    Titulo = "Confirmación de recepción",
                    Mensaje = $"La fecha prevista de llegada de «{articulo}», correspondiente al pedido #{detalle.PedidoId}, es el {detalle.FechaPrevistaLlegada.Value:dd/MM/yyyy}. Si has recibido el artículo, confirma su recepción desde Mis Pedidos.",
                    Fecha = DateTime.Now,
                    Leida = false
                });

                usuariosNotificados.Add(usuarioId);
            }

            if (hoy <= detalle.FechaLimiteReembolso.Value.Date)
            {
                contexto.Notificaciones.Add(new Notificaciones
                {
                    UsuarioId = usuarioId,
                    PedidoId = detalle.PedidoId,
                    Titulo = "Plazo de solicitud de reembolso",
                    Mensaje = $"El plazo para solicitar un reembolso de «{articulo}», correspondiente al pedido #{detalle.PedidoId}, finaliza el {detalle.FechaLimiteReembolso.Value:dd/MM/yyyy}. Si existe algún inconveniente, podrás presentar una solicitud dentro de este plazo.",
                    Fecha = DateTime.Now,
                    Leida = false
                });

                usuariosNotificados.Add(usuarioId);
            }

            detalle.NotificacionesLlegadaEnviadas = true;
        }

        var actualizado = await contexto.SaveChangesAsync() > 0;

        await transaccion.CommitAsync();

        foreach (var usuarioId in usuariosNotificados)
        {
            await ActualizarTiempoReal(usuarioId);
        }

        return Result.Success(actualizado);
    }

    public async Task<List<Notificaciones>> GetList(string usuarioId)
    {
        var resultado = await GetList(n => n.UsuarioId == usuarioId);

        return resultado.Value ?? new();
    }

    public async Task<int> ContarNoLeidas(string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Notificaciones.CountAsync(n => n.UsuarioId == usuarioId && !n.Leida);
    }

    public async Task<bool> MarcarLeida(int notificacionId, string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var notificacion = await contexto.Notificaciones
            .FirstOrDefaultAsync(n => n.NotificacionId == notificacionId && n.UsuarioId == usuarioId);

        if (notificacion == null)
            return false;

        if (notificacion.Leida)
            return true;

        notificacion.Leida = true;

        await contexto.SaveChangesAsync();
        await ActualizarTiempoReal(usuarioId);

        return true;
    }

    public async Task MarcarTodasLeidas(string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var notificaciones = await contexto.Notificaciones
            .Where(n => n.UsuarioId == usuarioId && !n.Leida)
            .ToListAsync();

        if (!notificaciones.Any())
            return;

        foreach (var notificacion in notificaciones)
        {
            notificacion.Leida = true;
        }

        await contexto.SaveChangesAsync();
        await ActualizarTiempoReal(usuarioId);
    }

    private async Task ActualizarTiempoReal(string usuarioId)
    {
        try
        {
            await tiempoReal.Enviar(usuarioId);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al actualizar las notificaciones: {ex.Message}");
        }
    }

    public async Task<string> ObtenerNombreUsuario(string? usuarioId)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            return "Usuario no identificado";

        await using var contexto = await contextFactory.CreateDbContextAsync();

        var usuario = await contexto.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == usuarioId);

        if (usuario == null)
            return "Usuario no identificado";

        var nombre = $"{usuario.Nombres} {usuario.Apellidos}".Trim();

        return string.IsNullOrWhiteSpace(nombre) ? "Usuario no identificado" : nombre;
    }
}
