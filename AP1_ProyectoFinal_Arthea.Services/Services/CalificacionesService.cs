using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using Aplicada1.Core;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Security.Claims;

namespace AP1_ProyectoFinal_Arthea.Services;

public record ResumenValoracion(double Promedio, int Total);

public class CalificacionesService(
    IDbContextFactory<Contexto> contextFactory,
    AuthenticationStateProvider authenticationStateProvider
) : IServiceResult<Calificaciones, int>, IDisposable
{
    private Task<AuthenticationState>? estadoAutenticacion;
    private bool suscrito;

    private Task<AuthenticationState> ObtenerEstadoAutenticacion()
    {
        if (!suscrito)
        {
            authenticationStateProvider.AuthenticationStateChanged += ActualizarEstadoAutenticacion;
            suscrito = true;
        }

        estadoAutenticacion ??= authenticationStateProvider.GetAuthenticationStateAsync();

        return estadoAutenticacion;
    }

    private void ActualizarEstadoAutenticacion(Task<AuthenticationState> nuevoEstado)
    {
        estadoAutenticacion = nuevoEstado;
    }

    public void Dispose()
    {
        if (suscrito)
        {
            authenticationStateProvider.AuthenticationStateChanged -= ActualizarEstadoAutenticacion;
            suscrito = false;
        }
    }

    private async Task<Clientes?> ObtenerCliente(Contexto contexto)
    {
        var authState = await ObtenerEstadoAutenticacion();
        var usuario = authState.User;

        if (usuario.Identity?.IsAuthenticated != true || !usuario.IsInRole("Cliente"))
            return null;

        var usuarioId = usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return await contexto.Clientes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.UsuarioId == usuarioId && c.Usuario != null && c.Usuario.Estado);
    }

    public async Task<Result> Guardar(Calificaciones calificacion)
    {
        if (calificacion.Puntuacion < 1 || calificacion.Puntuacion > 5)
            return Result.Success(false);

        if (calificacion.Comentario?.Length > 500)
            return Result.Success(false);

        var cantidadTipos = (calificacion.ObraId.HasValue ? 1 : 0) +
                            (calificacion.PortafolioId.HasValue ? 1 : 0) +
                            (calificacion.ServicioId.HasValue ? 1 : 0);

        if (cantidadTipos != 1)
            return Result.Success(false);

        if (calificacion.ServicioId.HasValue != calificacion.PedidoId.HasValue)
            return Result.Success(false);

        await using var contexto = await contextFactory.CreateDbContextAsync();

        var cliente = await ObtenerCliente(contexto);

        if (cliente is null)
            return Result.Success(false);

        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        int artistaId;

        if (calificacion.ObraId.HasValue)
        {
            var obra = await contexto.Obras.AsNoTracking()
                .FirstOrDefaultAsync(o => o.ObraId == calificacion.ObraId &&
                    o.Artista != null && o.Artista.Usuario != null && o.Artista.Usuario.Estado);

            if (obra is null)
                return Result.Success(false);

            artistaId = obra.ArtistaId;
        }
        else if (calificacion.PortafolioId.HasValue)
        {
            var portafolio = await contexto.Portafolios.AsNoTracking()
                .FirstOrDefaultAsync(p => p.PortafolioId == calificacion.PortafolioId &&
                    p.Artista != null && p.Artista.Usuario != null && p.Artista.Usuario.Estado);

            if (portafolio is null)
                return Result.Success(false);

            artistaId = portafolio.ArtistaId;
        }
        else
        {
            var detalle = await contexto.PedidosDetalles
                .Include(d => d.Servicio)
                .AsNoTracking()
                .FirstOrDefaultAsync(d =>
                    d.PedidoId == calificacion.PedidoId &&
                    d.ServicioId == calificacion.ServicioId &&
                    d.Estado == "Completado" &&
                    d.FechaCompletado != null &&
                    d.Pedido != null &&
                    d.Pedido.ClienteId == cliente.ClienteId &&
                    d.Pedido.UsuarioId == cliente.UsuarioId &&
                    d.Pedido.FechaPago != null &&
                    d.Pedido.EstadoPago == "Pagado" &&
                    d.Pedido.Estado != "Cancelado");

            if (detalle?.Servicio is null)
                return Result.Success(false);

            artistaId = detalle.Servicio.ArtistaId;
        }

        var existente = await contexto.Calificaciones.FirstOrDefaultAsync(c =>
            c.ClienteId == cliente.ClienteId &&
            c.ObraId == calificacion.ObraId &&
            c.PortafolioId == calificacion.PortafolioId &&
            c.ServicioId == calificacion.ServicioId &&
            c.PedidoId == calificacion.PedidoId);

        if (existente is null)
        {
            contexto.Calificaciones.Add(new Calificaciones
            {
                ClienteId = cliente.ClienteId,
                ArtistaId = artistaId,
                ObraId = calificacion.ObraId,
                PortafolioId = calificacion.PortafolioId,
                ServicioId = calificacion.ServicioId,
                PedidoId = calificacion.PedidoId,
                Puntuacion = calificacion.Puntuacion,
                Comentario = calificacion.Comentario?.Trim(),
                Fecha = DateTime.Now
            });
        }
        else
        {
            existente.ArtistaId = artistaId;
            existente.Puntuacion = calificacion.Puntuacion;
            existente.Comentario = calificacion.Comentario?.Trim();
        }

        await contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        return Result.Success(true);
    }

    public async Task<Result<Calificaciones?>> Buscar(int calificacionId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var authState = await ObtenerEstadoAutenticacion();
        var usuarioId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var esAdministrador = authState.User.IsInRole("Administrador");

        if (string.IsNullOrWhiteSpace(usuarioId))
            return Result.Success<Calificaciones?>(null);

        return await contexto.Calificaciones
            .Include(c => c.Cliente).ThenInclude(cl => cl!.Usuario)
            .Include(c => c.Artista).ThenInclude(a => a!.Usuario)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CalificacionId == calificacionId &&
                (esAdministrador || (c.Cliente != null && c.Cliente.UsuarioId == usuarioId)));
    }

    public async Task<Result> Eliminar(int calificacionId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var authState = await ObtenerEstadoAutenticacion();
        var usuarioId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var esAdministrador = authState.User.IsInRole("Administrador");

        if (string.IsNullOrWhiteSpace(usuarioId))
            return Result.Success(false);

        if (!await contexto.Users.AnyAsync(u => u.Id == usuarioId && u.Estado))
            return Result.Success(false);

        var eliminado = await contexto.Calificaciones
            .Where(c => c.CalificacionId == calificacionId &&
                (esAdministrador || (c.Cliente != null && c.Cliente.UsuarioId == usuarioId)))
            .ExecuteDeleteAsync() > 0;

        return Result.Success(eliminado);
    }

    public async Task<Result<List<Calificaciones>>> GetList(Expression<Func<Calificaciones, bool>> criterio)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var authState = await ObtenerEstadoAutenticacion();
        var usuarioId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var esAdministrador = authState.User.IsInRole("Administrador");
        var esArtista = authState.User.IsInRole("Artista");

        if (string.IsNullOrWhiteSpace(usuarioId))
            return new List<Calificaciones>();

        return await contexto.Calificaciones
            .Include(c => c.Cliente).ThenInclude(cl => cl!.Usuario)
            .Include(c => c.Artista).ThenInclude(a => a!.Usuario)
            .Where(c => esAdministrador ||
                (esArtista && c.Artista != null && c.Artista.UsuarioId == usuarioId) ||
                (c.Cliente != null && c.Cliente.UsuarioId == usuarioId))
            .Where(criterio)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Calificaciones?> ObtenerMiCalificacion(int? obraId = null, int? portafolioId = null, int? servicioId = null, int? pedidoId = null)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var cliente = await ObtenerCliente(contexto);

        if (cliente is null)
            return null;

        return await contexto.Calificaciones.AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.ClienteId == cliente.ClienteId &&
                c.ObraId == obraId &&
                c.PortafolioId == portafolioId &&
                c.ServicioId == servicioId &&
                c.PedidoId == pedidoId);
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosObras()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Calificaciones
            .Where(c => c.ObraId.HasValue)
            .GroupBy(c => c.ObraId!.Value)
            .ToDictionaryAsync(g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosPortafolios()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Calificaciones
            .Where(c => c.PortafolioId.HasValue)
            .GroupBy(c => c.PortafolioId!.Value)
            .ToDictionaryAsync(g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosServicios()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Calificaciones
            .Where(c => c.ServicioId.HasValue)
            .GroupBy(c => c.ServicioId!.Value)
            .ToDictionaryAsync(g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosArtistas()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Calificaciones
            .GroupBy(c => c.ArtistaId)
            .ToDictionaryAsync(g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }

    public async Task<Dictionary<int, ResumenValoracion>> ObtenerPromediosArtistasDelMes(int anio, int mes)
    {
        if (anio < 1 || anio > 9998 || mes < 1 || mes > 12)
            return new();

        var desde = new DateTime(anio, mes, 1);
        var hasta = desde.AddMonths(1);

        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Calificaciones
            .Where(c => c.Fecha >= desde && c.Fecha < hasta &&
                c.Artista != null && c.Artista.Usuario != null && c.Artista.Usuario.Estado)
            .GroupBy(c => c.ArtistaId)
            .ToDictionaryAsync(g => g.Key,
                g => new ResumenValoracion(Math.Round(g.Average(x => x.Puntuacion), 1), g.Count()));
    }
}
