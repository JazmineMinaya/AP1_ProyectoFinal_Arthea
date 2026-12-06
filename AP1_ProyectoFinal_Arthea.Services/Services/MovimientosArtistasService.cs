using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using Aplicada1.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Components.Authorization;
using System.Linq.Expressions;
using System.Security.Claims;

namespace AP1_ProyectoFinal_Arthea.Services;

public class MovimientosArtistasService(
    IDbContextFactory<Contexto> contextFactory,
    AuthenticationStateProvider authenticationStateProvider
) : IServiceResult<MovimientosArtistas, int>, IDisposable
{
    private Task<AuthenticationState>? autenticacionActual;
    private bool suscrito;

    public async Task<Result> Guardar(MovimientosArtistas movimiento)
    {
        return await Task.FromResult(Result.Success(false));
    }

    public async Task<Result> Eliminar(int movimientoId)
    {
        return await Task.FromResult(Result.Success(false));
    }

    private async Task<IQueryable<MovimientosArtistas>> ConsultaAutorizada(Contexto contexto)
    {
        var autenticacion = await ObtenerAutenticacion();
        var usuario = autenticacion.User;

        var usuarioId = usuario.FindFirstValue(ClaimTypes.NameIdentifier);

        var consulta = contexto.MovimientosArtistas
            .Include(m => m.Artista).ThenInclude(a => a!.Usuario)
            .Include(m => m.ReembolsoDetalle).ThenInclude(d => d!.Reembolso)
            .Include(m => m.ReembolsoDetalle).ThenInclude(d => d!.Detalle).ThenInclude(d => d!.Obra)
            .Include(m => m.ReembolsoDetalle).ThenInclude(d => d!.Detalle).ThenInclude(d => d!.Servicio)
            .AsNoTracking();

        if (usuario.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(usuarioId))
            return consulta.Where(m => false);

        var usuarioActivo = await contexto.Users.AnyAsync(u => u.Id == usuarioId && u.Estado);

        if (!usuarioActivo)
            return consulta.Where(m => false);

        if (usuario.IsInRole("Administrador"))
            return consulta;

        if (usuario.IsInRole("Artista"))
            return consulta.Where(m => m.Artista != null && m.Artista.UsuarioId == usuarioId);

        return consulta.Where(m => false);
    }

    public async Task<Result<MovimientosArtistas?>> Buscar(int movimientoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var consulta = await ConsultaAutorizada(contexto);

        return await consulta.FirstOrDefaultAsync(m => m.MovimientoId == movimientoId);
    }

    public async Task<Result<List<MovimientosArtistas>>> GetList(Expression<Func<MovimientosArtistas, bool>> criterio)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var consulta = await ConsultaAutorizada(contexto);

        return await consulta
            .Where(criterio)
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.MovimientoId)
            .ToListAsync();
    }

    public async Task<decimal> GetTotalCargos(int artistaId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var consulta = await ConsultaAutorizada(contexto);

        return await consulta
            .Where(m => m.ArtistaId == artistaId && m.Tipo == "Cargo")
            .SumAsync(m => m.Monto);
    }

    private Task<AuthenticationState> ObtenerAutenticacion()
    {
        if (!suscrito)
        {
            authenticationStateProvider.AuthenticationStateChanged += ActualizarAutenticacion;
            suscrito = true;
        }

        autenticacionActual ??= authenticationStateProvider.GetAuthenticationStateAsync();

        return autenticacionActual;
    }

    private void ActualizarAutenticacion(Task<AuthenticationState> autenticacion)
    {
        autenticacionActual = autenticacion;
    }

    public void Dispose()
    {
        if (suscrito)
        {
            authenticationStateProvider.AuthenticationStateChanged -= ActualizarAutenticacion;
            suscrito = false;
        }

        autenticacionActual = null;
    }
}
