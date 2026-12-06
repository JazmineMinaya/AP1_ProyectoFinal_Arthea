using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using Aplicada1.Core;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Security.Claims;

namespace AP1_ProyectoFinal_Arthea.Services;

public class ReembolsosService(
    IDbContextFactory<Contexto> contextFactory,
    UserManager<Usuarios> userManager,
    NotificacionesService notificacionesService,
    AuthenticationStateProvider authenticationStateProvider
) : IServiceResult<Reembolsos, int>, IDisposable
{
    private const decimal PorcentajeReembolsoPermitido = 50m;

    public decimal CalcularMontoReembolso(PedidosDetalle detalle)
    {
        var subtotal = Math.Round(Convert.ToDecimal(detalle.Precio) * detalle.Cantidad, 2, MidpointRounding.AwayFromZero);

        return Math.Round(subtotal * PorcentajeReembolsoPermitido / 100m, 2, MidpointRounding.AwayFromZero);
    }

    public async Task<Result> Guardar(Reembolsos reembolso)
    {
        if (reembolso.ReembolsoId == 0)
            return Result.Success(await Insertar(reembolso));

        return Result.Success(await Modificar(reembolso));
    }

    private async Task<string?> ObtenerUsuarioActual()
    {
        var autenticacion = await ObtenerAutenticacion();

        if (autenticacion.User.Identity?.IsAuthenticated != true || !autenticacion.User.IsInRole("Cliente"))
            return null;

        return autenticacion.User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task<bool> Existe(int reembolsoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Reembolsos.AnyAsync(r => r.ReembolsoId == reembolsoId);
    }

    private bool ValidarSolicitud(Reembolsos reembolso)
    {
        if (reembolso.PedidoId <= 0 ||
            string.IsNullOrWhiteSpace(reembolso.Motivo) ||
            string.IsNullOrWhiteSpace(reembolso.Descripcion) ||
            reembolso.Motivo.Length > 100 ||
            reembolso.Descripcion.Length > 1000 ||
            !reembolso.ReembolsosDetalle.Any() ||
            reembolso.Evidencias.Count > 3)
            return false;

        if (reembolso.Motivo != "Artículo no recibido" &&
            reembolso.Motivo != "Artículo dañado" &&
            reembolso.Motivo != "Artículo diferente al solicitado" &&
            reembolso.Motivo != "Servicio incompleto" &&
            reembolso.Motivo != "Otro")
            return false;

        if (reembolso.Motivo != "Artículo no recibido" && !reembolso.Evidencias.Any())
            return false;

        foreach (var evidencia in reembolso.Evidencias)
        {
            if (!ValidarEvidencia(evidencia.Imagen))
                return false;
        }

        return reembolso.ReembolsosDetalle.Select(d => d.DetalleId).Distinct().Count() == reembolso.ReembolsosDetalle.Count;
    }

    private async Task<bool> Insertar(Reembolsos reembolso)
    {
        var usuarioId = await ObtenerUsuarioActual();

        if (string.IsNullOrWhiteSpace(usuarioId) || !ValidarSolicitud(reembolso))
            return false;

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var cliente = await contexto.Clientes.Include(c => c.Usuario)
            .FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

        if (cliente?.Usuario == null || !cliente.Usuario.Estado)
            return false;

        if (!await userManager.IsInRoleAsync(cliente.Usuario, "Cliente"))
            return false;

        var detallesIds = reembolso.ReembolsosDetalle.Select(d => d.DetalleId).ToList();

        var detalles = await ConsultaElegibles(contexto, usuarioId)
            .Where(d => d.PedidoId == reembolso.PedidoId && detallesIds.Contains(d.DetalleId))
            .ToListAsync();

        if (detalles.Count != detallesIds.Count)
            return false;

        var solicitud = new Reembolsos
        {
            PedidoId = reembolso.PedidoId,
            ClienteId = cliente.ClienteId,
            Fecha = DateTime.Now,
            Motivo = reembolso.Motivo.Trim(),
            Descripcion = reembolso.Descripcion.Trim(),
            Estado = "Pendiente"
        };

        foreach (var detalle in detalles)
        {
            var monto = CalcularMontoReembolso(detalle);

            if (monto <= 0)
                return false;

            solicitud.ReembolsosDetalle.Add(new ReembolsosDetalle
            {
                DetalleId = detalle.DetalleId,
                PorcentajeReembolso = PorcentajeReembolsoPermitido,
                MontoSolicitado = monto,
                Estado = "Pendiente"
            });
        }

        solicitud.MontoSolicitado = solicitud.ReembolsosDetalle.Sum(d => d.MontoSolicitado);

        foreach (var evidencia in reembolso.Evidencias)
        {
            solicitud.Evidencias.Add(new ReembolsosEvidencias
            {
                Imagen = evidencia.Imagen
            });
        }

        contexto.Reembolsos.Add(solicitud);

        if (await contexto.SaveChangesAsync() <= 0)
            return false;

        await transaccion.CommitAsync();

        reembolso.ReembolsoId = solicitud.ReembolsoId;
        reembolso.ClienteId = solicitud.ClienteId;
        reembolso.MontoSolicitado = solicitud.MontoSolicitado;

        await NotificarSolicitud(solicitud, usuarioId);

        return true;
    }

    private async Task<bool> Modificar(Reembolsos reembolso)
    {
        var usuarioId = await ObtenerUsuarioActual();

        if (string.IsNullOrWhiteSpace(usuarioId) || !ValidarSolicitud(reembolso))
            return false;

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var solicitud = await contexto.Reembolsos
            .Include(r => r.Cliente).ThenInclude(c => c!.Usuario)
            .Include(r => r.ReembolsosDetalle)
            .Include(r => r.Evidencias)
            .FirstOrDefaultAsync(r => r.ReembolsoId == reembolso.ReembolsoId &&
                                      r.Cliente != null &&
                                      r.Cliente.UsuarioId == usuarioId);

        if (solicitud == null || solicitud.Estado != "Pendiente" ||
            solicitud.Cliente?.Usuario?.Estado != true ||
            solicitud.PedidoId != reembolso.PedidoId)
            return false;

        var detallesIds = reembolso.ReembolsosDetalle.Select(d => d.DetalleId).ToList();

        var detalles = await ConsultaElegibles(contexto, usuarioId, solicitud.ReembolsoId)
            .Where(d => d.PedidoId == solicitud.PedidoId && detallesIds.Contains(d.DetalleId))
            .ToListAsync();

        if (detalles.Count != detallesIds.Count)
            return false;

        solicitud.Motivo = reembolso.Motivo.Trim();
        solicitud.Descripcion = reembolso.Descripcion.Trim();

        contexto.ReembolsosDetalles.RemoveRange(solicitud.ReembolsosDetalle);
        contexto.ReembolsosEvidencias.RemoveRange(solicitud.Evidencias);

        solicitud.ReembolsosDetalle.Clear();
        solicitud.Evidencias.Clear();

        foreach (var detalle in detalles)
        {
            var monto = CalcularMontoReembolso(detalle);

            if (monto <= 0)
                return false;

            solicitud.ReembolsosDetalle.Add(new ReembolsosDetalle
            {
                DetalleId = detalle.DetalleId,
                PorcentajeReembolso = PorcentajeReembolsoPermitido,
                MontoSolicitado = monto,
                Estado = "Pendiente"
            });
        }

        foreach (var evidencia in reembolso.Evidencias)
        {
            solicitud.Evidencias.Add(new ReembolsosEvidencias
            {
                Imagen = evidencia.Imagen
            });
        }

        solicitud.MontoSolicitado = solicitud.ReembolsosDetalle.Sum(d => d.MontoSolicitado);

        await contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        reembolso.MontoSolicitado = solicitud.MontoSolicitado;

        return true;
    }

    public async Task<Result> Eliminar(int reembolsoId)
    {
        var usuarioId = await ObtenerUsuarioActual();

        if (string.IsNullOrWhiteSpace(usuarioId))
            return Result.Success(false);

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var solicitud = await contexto.Reembolsos
            .Include(r => r.Cliente).ThenInclude(c => c!.Usuario)
            .Include(r => r.ReembolsosDetalle)
            .Include(r => r.Evidencias)
            .FirstOrDefaultAsync(r => r.ReembolsoId == reembolsoId &&
                                      r.Cliente != null &&
                                      r.Cliente.UsuarioId == usuarioId);

        if (solicitud == null || solicitud.Estado != "Pendiente" ||
            solicitud.Cliente?.Usuario?.Estado != true)
            return Result.Success(false);

        contexto.ReembolsosDetalles.RemoveRange(solicitud.ReembolsosDetalle);
        contexto.ReembolsosEvidencias.RemoveRange(solicitud.Evidencias);
        contexto.Reembolsos.Remove(solicitud);

        var eliminado = await contexto.SaveChangesAsync() > 0;

        if (eliminado)
            await transaccion.CommitAsync();

        return Result.Success(eliminado);
    }

    private IQueryable<PedidosDetalle> ConsultaElegibles(Contexto contexto, string usuarioId, int reembolsoId = 0)
    {
        var hoy = DateTime.Today;

        return contexto.PedidosDetalles.Where(d =>
            d.Pedido != null &&
            d.Pedido.UsuarioId == usuarioId &&
            d.Pedido.FechaConfirmacion != null &&
            d.Pedido.EstadoPago == "Pagado" &&
            d.Pedido.Estado != "Cancelado" &&
            d.Pedido.Estado != "Reembolsado" &&
            (d.Estado == "Entregado" || d.Estado == "Completado") &&
            d.FechaPrevistaLlegada.HasValue &&
            d.FechaLimiteReembolso.HasValue &&
            d.FechaPrevistaLlegada.Value.Date <= hoy &&
            d.FechaLimiteReembolso.Value.Date >= hoy &&
            !contexto.ReembolsosDetalles.Any(r => r.DetalleId == d.DetalleId && r.ReembolsoId != reembolsoId));
    }

    public async Task<List<PedidosDetalle>> GetDetallesElegibles(string usuarioId, int reembolsoId = 0)
    {
        var usuarioActual = await ObtenerUsuarioActual();

        if (string.IsNullOrWhiteSpace(usuarioActual) || usuarioActual != usuarioId)
            return new();

        await using var contexto = await contextFactory.CreateDbContextAsync();

        if (reembolsoId > 0 && !await contexto.Reembolsos.AnyAsync(r =>
            r.ReembolsoId == reembolsoId &&
            r.Estado == "Pendiente" &&
            r.Cliente != null &&
            r.Cliente.UsuarioId == usuarioId))
            return new();

        return await ConsultaElegibles(contexto, usuarioId, reembolsoId)
            .Include(d => d.Pedido)
            .Include(d => d.Obra)
            .Include(d => d.Servicio)
            .AsNoTracking()
            .OrderByDescending(d => d.PedidoId)
            .ThenBy(d => d.DetalleId)
            .ToListAsync();
    }

    public async Task<Result<Reembolsos?>> Buscar(int reembolsoId)
    {
        var autenticacion = await ObtenerAutenticacion();
        var usuarioId = autenticacion.User.FindFirstValue(ClaimTypes.NameIdentifier);

        await using var contexto = await contextFactory.CreateDbContextAsync();

        var consulta = ConsultaReembolsos(contexto).Where(r => r.ReembolsoId == reembolsoId);

        if (autenticacion.User.IsInRole("Administrador"))
            return await consulta.FirstOrDefaultAsync();

        if (autenticacion.User.IsInRole("Cliente") && !string.IsNullOrWhiteSpace(usuarioId))
            return await consulta.FirstOrDefaultAsync(r => r.Cliente != null && r.Cliente.UsuarioId == usuarioId);

        return (Reembolsos?)null;
    }

    public async Task<Result<Reembolsos?>> Buscar(int reembolsoId, string usuarioId)
    {
        var usuarioActual = await ObtenerUsuarioActual();

        if (string.IsNullOrWhiteSpace(usuarioActual) || usuarioActual != usuarioId)
            return (Reembolsos?)null;

        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await ConsultaReembolsos(contexto)
            .FirstOrDefaultAsync(r => r.ReembolsoId == reembolsoId &&
                                      r.Cliente != null &&
                                      r.Cliente.UsuarioId == usuarioId);
    }

    public async Task<Result<List<Reembolsos>>> GetList(Expression<Func<Reembolsos, bool>> criterio)
    {
        var autenticacion = await ObtenerAutenticacion();
        var usuarioId = autenticacion.User.FindFirstValue(ClaimTypes.NameIdentifier);

        await using var contexto = await contextFactory.CreateDbContextAsync();

        var consulta = ConsultaReembolsos(contexto).Where(criterio);

        if (!autenticacion.User.IsInRole("Administrador"))
        {
            if (!autenticacion.User.IsInRole("Cliente") || string.IsNullOrWhiteSpace(usuarioId))
                return new List<Reembolsos>();

            consulta = consulta.Where(r => r.Cliente != null && r.Cliente.UsuarioId == usuarioId);
        }

        return await consulta.OrderByDescending(r => r.Fecha)
            .ThenByDescending(r => r.ReembolsoId)
            .ToListAsync();
    }

    public async Task<List<Reembolsos>> GetReembolsosCliente(string usuarioId)
    {
        var usuarioActual = await ObtenerUsuarioActual();

        if (string.IsNullOrWhiteSpace(usuarioActual) || usuarioActual != usuarioId)
            return new();

        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Reembolsos
            .Include(r => r.Pedido)
            .Include(r => r.Cliente)
            .Where(r => r.Cliente != null && r.Cliente.UsuarioId == usuarioId)
            .AsNoTracking()
            .OrderByDescending(r => r.Fecha)
            .ThenByDescending(r => r.ReembolsoId)
            .ToListAsync();
    }

    private IQueryable<Reembolsos> ConsultaReembolsos(Contexto contexto)
    {
        return contexto.Reembolsos
            .Include(r => r.Pedido).ThenInclude(p => p!.Factura)
            .Include(r => r.Cliente).ThenInclude(c => c!.Usuario)
            .Include(r => r.AdministradorUsuario)
            .Include(r => r.ReembolsosDetalle).ThenInclude(d => d.Detalle).ThenInclude(d => d!.Obra)
            .Include(r => r.ReembolsosDetalle).ThenInclude(d => d.Detalle).ThenInclude(d => d!.Servicio)
            .Include(r => r.Evidencias)
            .AsSplitQuery()
            .AsNoTracking();
    }

    private async Task<string?> ObtenerAdministradorActual()
    {
        var autenticacion = await ObtenerAutenticacion();

        if (autenticacion.User.Identity?.IsAuthenticated != true || !autenticacion.User.IsInRole("Administrador"))
            return null;

        var usuarioId = autenticacion.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(usuarioId))
            return null;

        var usuario = await userManager.FindByIdAsync(usuarioId);

        if (usuario == null || !usuario.Estado || !await userManager.IsInRoleAsync(usuario, "Administrador"))
            return null;

        return usuarioId;
    }

    private bool ValidarEvidencia(string imagen)
    {
        if (string.IsNullOrWhiteSpace(imagen) || imagen.Length > 2800000)
            return false;

        var separador = imagen.IndexOf(',');

        if (separador <= 0)
            return false;

        var encabezado = imagen.Substring(0, separador);

        if (encabezado != "data:image/jpeg;base64" &&
            encabezado != "data:image/png;base64" &&
            encabezado != "data:image/webp;base64")
            return false;

        try
        {
            var bytes = Convert.FromBase64String(imagen.Substring(separador + 1));

            if (bytes.Length < 12 || bytes.Length > 2 * 1024 * 1024)
                return false;

            if (encabezado == "data:image/jpeg;base64")
                return bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;

            if (encabezado == "data:image/png;base64")
                return bytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

            return bytes.Take(4).SequenceEqual(new byte[] { 82, 73, 70, 70 }) &&
                   bytes.Skip(8).Take(4).SequenceEqual(new byte[] { 87, 69, 66, 80 });
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private async Task NotificarSolicitud(Reembolsos reembolso, string usuarioId)
    {
        try
        {
            var cliente = await notificacionesService.ObtenerNombreUsuario(usuarioId);

            await notificacionesService.Enviar(usuarioId,
                "Solicitud de reembolso registrada",
                $"Tu solicitud de reembolso #{reembolso.ReembolsoId}, correspondiente al pedido #{reembolso.PedidoId}, ha sido registrada por RD$ {reembolso.MontoSolicitado:N2} y está pendiente de evaluación.",
                reembolso.PedidoId);

            await NotificarAdministradores(
                "Nueva solicitud de reembolso",
                $"El cliente {cliente} ha solicitado un reembolso de RD$ {reembolso.MontoSolicitado:N2}. Solicitud #{reembolso.ReembolsoId}, pedido #{reembolso.PedidoId}. Motivo: {reembolso.Motivo}.",
                reembolso.PedidoId);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al notificar la solicitud de reembolso: {ex.Message}");
        }
    }

    public async Task<List<Reembolsos>> GetReembolsosAdministrador()
    {
        var administradorId = await ObtenerAdministradorActual();

        if (string.IsNullOrWhiteSpace(administradorId))
            return new();

        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Reembolsos
            .Include(r => r.Cliente).ThenInclude(c => c!.Usuario)
            .Include(r => r.Pedido)
            .AsNoTracking()
            .OrderByDescending(r => r.Fecha)
            .ThenByDescending(r => r.ReembolsoId)
            .ToListAsync();
    }

    public async Task<bool> IniciarRevision(int reembolsoId)
    {
        var administradorId = await ObtenerAdministradorActual();

        if (string.IsNullOrWhiteSpace(administradorId))
            return false;

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var solicitud = await contexto.Reembolsos
            .Include(r => r.Cliente)
            .Include(r => r.ReembolsosDetalle)
            .FirstOrDefaultAsync(r => r.ReembolsoId == reembolsoId);

        if (solicitud == null || solicitud.Estado != "Pendiente")
            return false;

        solicitud.Estado = "EnRevision";
        solicitud.AdministradorUsuarioId = administradorId;

        foreach (var detalle in solicitud.ReembolsosDetalle)
        {
            detalle.Estado = "EnRevision";
        }

        await contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        var nombreCliente = await notificacionesService.ObtenerNombreUsuario(solicitud.Cliente?.UsuarioId);
        var nombreAdministrador = await notificacionesService.ObtenerNombreUsuario(administradorId);

        await NotificarEvaluacion(solicitud.Cliente?.UsuarioId,
            "Solicitud de reembolso en revisión",
            $"Tu solicitud de reembolso #{solicitud.ReembolsoId} está siendo evaluada por la administración.",
            $"El administrador {nombreAdministrador} ha iniciado la evaluación de la solicitud de reembolso #{solicitud.ReembolsoId} del cliente {nombreCliente}. Pedido #{solicitud.PedidoId}.",
            solicitud.PedidoId);

        return true;
    }

    public async Task<bool> EvaluarSolicitud(int reembolsoId, Dictionary<int, decimal> montosAprobados, string observaciones)
    {
        var administradorId = await ObtenerAdministradorActual();

        if (string.IsNullOrWhiteSpace(administradorId) ||
            string.IsNullOrWhiteSpace(observaciones) ||
            observaciones.Length > 1000 ||
            montosAprobados == null)
            return false;

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var solicitud = await contexto.Reembolsos
            .Include(r => r.Cliente)
            .Include(r => r.Pedido)
            .Include(r => r.ReembolsosDetalle).ThenInclude(d => d.Detalle)
            .FirstOrDefaultAsync(r => r.ReembolsoId == reembolsoId);

        if (solicitud == null ||
            solicitud.Estado != "EnRevision" ||
            solicitud.Pedido == null ||
            solicitud.Pedido.EstadoPago != "Pagado" ||
            solicitud.Pedido.Estado == "Cancelado" ||
            !solicitud.ReembolsosDetalle.Any())
            return false;

        if (montosAprobados.Keys.Any(id => !solicitud.ReembolsosDetalle.Any(d => d.ReembolsoDetalleId == id)))
            return false;

        foreach (var detalle in solicitud.ReembolsosDetalle)
        {
            if (detalle.Detalle == null || detalle.Detalle.PedidoId != solicitud.PedidoId)
                return false;

            var monto = montosAprobados.GetValueOrDefault(detalle.ReembolsoDetalleId, 0m);
            var montoPermitido = CalcularMontoReembolso(detalle.Detalle);

            if (monto != 0m)
            {
                if (detalle.PorcentajeReembolso != PorcentajeReembolsoPermitido ||
                    montoPermitido <= 0 ||
                    detalle.MontoSolicitado != montoPermitido ||
                    monto != montoPermitido)
                    return false;

                if (detalle.Detalle.Estado != "Entregado" && detalle.Detalle.Estado != "Completado")
                    return false;
            }

            detalle.MontoAprobado = monto;
            detalle.Estado = monto > 0 ? "Aprobado" : "Rechazado";
        }

        solicitud.MontoAprobado = solicitud.ReembolsosDetalle.Sum(d => d.MontoAprobado);
        solicitud.Estado = solicitud.MontoAprobado > 0 ? "Aprobado" : "Rechazado";
        solicitud.FechaRespuesta = DateTime.Now;
        solicitud.ObservacionesAdministrador = observaciones.Trim();
        solicitud.AdministradorUsuarioId = administradorId;

        if (await contexto.SaveChangesAsync() <= 0)
            return false;

        await transaccion.CommitAsync();

        var nombreCliente = await notificacionesService.ObtenerNombreUsuario(solicitud.Cliente?.UsuarioId);
        var nombreAdministrador = await notificacionesService.ObtenerNombreUsuario(administradorId);

        var titulo = solicitud.Estado == "Aprobado"
            ? "Solicitud de reembolso aprobada"
            : "Solicitud de reembolso rechazada";

        var mensaje = solicitud.Estado == "Aprobado"
            ? $"Tu solicitud de reembolso #{solicitud.ReembolsoId} ha sido aprobada por RD$ {solicitud.MontoAprobado:N2}. La devolución está pendiente de ejecución."
            : $"Tu solicitud de reembolso #{solicitud.ReembolsoId} ha sido rechazada. Motivo: {solicitud.ObservacionesAdministrador}";

        var mensajeAdministrador = solicitud.Estado == "Aprobado"
            ? $"El administrador {nombreAdministrador} ha aprobado un reembolso de RD$ {solicitud.MontoAprobado:N2} al cliente {nombreCliente}. Solicitud #{solicitud.ReembolsoId}, pedido #{solicitud.PedidoId}. Pendiente de ejecución."
            : $"El administrador {nombreAdministrador} ha rechazado la solicitud de reembolso #{solicitud.ReembolsoId} del cliente {nombreCliente}. Pedido #{solicitud.PedidoId}. Motivo: {solicitud.ObservacionesAdministrador}";

        await NotificarEvaluacion(solicitud.Cliente?.UsuarioId, titulo, mensaje, mensajeAdministrador, solicitud.PedidoId);

        return true;
    }

    public async Task<bool> EjecutarReembolso(int reembolsoId)
    {
        var administradorId = await ObtenerAdministradorActual();

        if (string.IsNullOrWhiteSpace(administradorId))
            return false;

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var solicitud = await contexto.Reembolsos
            .Include(r => r.Cliente)
            .Include(r => r.Pedido).ThenInclude(p => p!.Factura)
            .Include(r => r.Pedido).ThenInclude(p => p!.PedidosDetalle)
            .Include(r => r.ReembolsosDetalle).ThenInclude(d => d.Detalle).ThenInclude(d => d!.Obra).ThenInclude(o => o!.Artista)
            .Include(r => r.ReembolsosDetalle).ThenInclude(d => d.Detalle).ThenInclude(d => d!.Servicio).ThenInclude(s => s!.Artista)
            .FirstOrDefaultAsync(r => r.ReembolsoId == reembolsoId);

        if (solicitud == null ||
            solicitud.Estado != "Aprobado" ||
            solicitud.FechaReembolso.HasValue ||
            solicitud.MontoAprobado <= 0 ||
            solicitud.Pedido == null ||
            solicitud.Pedido.EstadoPago != "Pagado" ||
            solicitud.Pedido.Estado == "Cancelado" ||
            solicitud.Pedido.Factura == null)
            return false;

        var pedido = solicitud.Pedido;

        var detallesAprobados = solicitud.ReembolsosDetalle
            .Where(d => d.Estado == "Aprobado" && d.MontoAprobado > 0)
            .ToList();

        if (!detallesAprobados.Any() || detallesAprobados.Sum(d => d.MontoAprobado) != solicitud.MontoAprobado)
            return false;

        var totalPedido = Math.Round(Convert.ToDecimal(pedido.Total), 2, MidpointRounding.AwayFromZero);
        var montoAnterior = Math.Round(Convert.ToDecimal(pedido.MontoReembolsado), 2, MidpointRounding.AwayFromZero);
        var nuevoMonto = montoAnterior + solicitud.MontoAprobado;

        if (nuevoMonto > totalPedido)
            return false;

        var ahora = DateTime.Now;
        var movimientos = new List<MovimientosArtistas>();

        foreach (var detalle in detallesAprobados)
        {
            var articulo = detalle.Detalle;

            if (articulo == null ||
                articulo.PedidoId != pedido.PedidoId ||
                detalle.PorcentajeReembolso != PorcentajeReembolsoPermitido ||
                detalle.MontoAprobado != detalle.MontoSolicitado ||
                detalle.MontoAprobado != CalcularMontoReembolso(articulo) ||
                (articulo.Estado != "Entregado" && articulo.Estado != "Completado"))
                return false;

            if (!articulo.PorcentajeComision.HasValue ||
                !articulo.MontoComision.HasValue ||
                !articulo.IngresoArtista.HasValue)
                return false;

            var subtotal = Math.Round(Convert.ToDecimal(articulo.Precio) * articulo.Cantidad, 2, MidpointRounding.AwayFromZero);

            if (articulo.PorcentajeComision.Value < 0 ||
                articulo.PorcentajeComision.Value > 100 ||
                articulo.MontoComision.Value < 0 ||
                articulo.IngresoArtista.Value < 0 ||
                articulo.MontoComision.Value + articulo.IngresoArtista.Value != subtotal)
                return false;

            var artista = articulo.ObraId.HasValue
                ? articulo.Obra?.Artista
                : articulo.Servicio?.Artista;

            if (artista == null)
                return false;

            if (await contexto.MovimientosArtistas.AnyAsync(m => m.ReembolsoDetalleId == detalle.ReembolsoDetalleId))
                return false;

            var montoArthea = Math.Round(detalle.MontoAprobado * articulo.PorcentajeComision.Value / 100m, 2, MidpointRounding.AwayFromZero);
            var montoArtista = detalle.MontoAprobado - montoArthea;

            if (montoArthea < 0 ||
                montoArtista < 0 ||
                montoArthea > articulo.MontoComision.Value ||
                montoArtista > articulo.IngresoArtista.Value)
                return false;

            detalle.MontoReembolsoArthea = montoArthea;
            detalle.MontoReembolsoArtista = montoArtista;
            detalle.Estado = "Reembolsado";

            var nombreArticulo = articulo.ObraId.HasValue
                ? articulo.Obra?.Titulo ?? "Obra"
                : articulo.Servicio?.Nombre ?? "Servicio";

            var concepto = $"Reembolso #{solicitud.ReembolsoId} del pedido #{pedido.PedidoId}: {nombreArticulo}";

            if (montoArtista > 0)
            {
                movimientos.Add(new MovimientosArtistas
                {
                    ArtistaId = artista.ArtistaId,
                    ReembolsoDetalleId = detalle.ReembolsoDetalleId,
                    Fecha = ahora,
                    Tipo = "Cargo",
                    Concepto = concepto.Length > 500 ? concepto.Substring(0, 500) : concepto,
                    Monto = montoArtista
                });
            }

            if (detalle.MontoAprobado == subtotal)
                articulo.Estado = "Reembolsado";
        }

        contexto.MovimientosArtistas.AddRange(movimientos);

        solicitud.Estado = "Reembolsado";
        solicitud.FechaReembolso = ahora;

        pedido.MontoReembolsado = Convert.ToDouble(nuevoMonto);
        pedido.FechaReembolso = ahora;

        if (nuevoMonto == totalPedido)
        {
            pedido.Estado = "Reembolsado";
            pedido.EstadoPago = "Reembolsado";
            pedido.Factura.Estado = "Reembolsada";
        }
        else
        {
            pedido.Factura.Estado = "ReembolsadaParcialmente";

            var detalles = pedido.PedidosDetalle
                .Where(d => d.Estado != "Rechazado" && d.Estado != "Vencido" && d.Estado != "Reembolsado")
                .ToList();

            if (detalles.Any())
            {
                if (detalles.All(d => d.Estado == "Completado"))
                {
                    pedido.Estado = "Completado";
                    pedido.FechaRecepcion ??= ahora;
                }
                else if (detalles.All(d => d.Estado == "Entregado" || d.Estado == "Completado"))
                {
                    pedido.Estado = "Entregado";
                }
                else
                {
                    pedido.Estado = "EnProceso";
                }
            }
        }

        if (await contexto.SaveChangesAsync() <= 0)
            return false;

        await transaccion.CommitAsync();

        var nombreCliente = await notificacionesService.ObtenerNombreUsuario(solicitud.Cliente?.UsuarioId);
        var nombreAdministrador = await notificacionesService.ObtenerNombreUsuario(administradorId);

        await NotificarEvaluacion(solicitud.Cliente?.UsuarioId,
            "Reembolso realizado",
            $"Se ha registrado la devolución de RD$ {solicitud.MontoAprobado:N2}, correspondiente a tu solicitud de reembolso #{solicitud.ReembolsoId} del pedido #{solicitud.PedidoId}.",
            $"El administrador {nombreAdministrador} ha registrado un reembolso de RD$ {solicitud.MontoAprobado:N2} al cliente {nombreCliente}. Solicitud #{solicitud.ReembolsoId}, pedido #{solicitud.PedidoId}.",
            solicitud.PedidoId);

        await NotificarCargosArtistas(movimientos, solicitud.ReembolsoId, solicitud.PedidoId);

        return true;
    }

    private async Task NotificarCargosArtistas(List<MovimientosArtistas> movimientos, int reembolsoId, int pedidoId)
    {
        try
        {
            await using var contexto = await contextFactory.CreateDbContextAsync();

            var pedido = await contexto.Pedidos.AsNoTracking()
                .FirstOrDefaultAsync(p => p.PedidoId == pedidoId);

            var nombreCliente = await notificacionesService.ObtenerNombreUsuario(pedido?.UsuarioId);

            foreach (var grupo in movimientos.GroupBy(m => m.ArtistaId))
            {
                try
                {
                    var artista = await contexto.Artistas.AsNoTracking()
                        .FirstOrDefaultAsync(a => a.ArtistaId == grupo.Key);

                    if (artista == null || string.IsNullOrWhiteSpace(artista.UsuarioId))
                        continue;

                    var nombreArtista = await notificacionesService.ObtenerNombreUsuario(artista.UsuarioId);
                    var monto = grupo.Sum(m => m.Monto);

                    await notificacionesService.Enviar(artista.UsuarioId,
                        "Cargo por reembolso",
                        $"Se ha registrado un cargo de RD$ {monto:N2} correspondiente al reembolso #{reembolsoId} del cliente {nombreCliente}, pedido #{pedidoId}. El importe será reflejado en tus ingresos netos.",
                        pedidoId);

                    await NotificarAdministradores(
                        "Cargo por reembolso",
                        $"Se ha aplicado un cargo de RD$ {monto:N2} al artista {nombreArtista}, correspondiente al reembolso #{reembolsoId} del cliente {nombreCliente}. Pedido #{pedidoId}.",
                        pedidoId);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error al notificar al artista #{grupo.Key}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al notificar los cargos por reembolso: {ex.Message}");
        }
    }

    private async Task NotificarEvaluacion(string? usuarioId, string titulo, string mensaje, string mensajeAdministrador, int pedidoId)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(usuarioId))
            {
                await notificacionesService.Enviar(usuarioId, titulo, mensaje, pedidoId);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al notificar al cliente: {ex.Message}");
        }

        await NotificarAdministradores(titulo, mensajeAdministrador, pedidoId);
    }

    private async Task NotificarAdministradores(string titulo, string mensaje, int pedidoId)
    {
        try
        {
            var administradores = await userManager.GetUsersInRoleAsync("Administrador");

            foreach (var administrador in administradores.Where(a => a.Estado))
            {
                try
                {
                    await notificacionesService.Enviar(administrador.Id, titulo, mensaje, pedidoId);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error al notificar al administrador: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al obtener los administradores: {ex.Message}");
        }
    }

    private Task<AuthenticationState>? estadoAutenticacion;
    private bool suscrito;

    private async Task<AuthenticationState> ObtenerAutenticacion()
    {
        if (!suscrito)
        {
            authenticationStateProvider.AuthenticationStateChanged += ActualizarAutenticacion;
            suscrito = true;
        }

        estadoAutenticacion ??= authenticationStateProvider.GetAuthenticationStateAsync();

        return await estadoAutenticacion;
    }

    private void ActualizarAutenticacion(Task<AuthenticationState> autenticacion)
    {
        estadoAutenticacion = autenticacion;
    }

    public void Dispose()
    {
        authenticationStateProvider.AuthenticationStateChanged -= ActualizarAutenticacion;
    }
}
