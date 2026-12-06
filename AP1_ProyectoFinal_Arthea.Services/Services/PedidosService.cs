using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Data.DTOs;
using AP1_ProyectoFinal_Arthea.Models;
using Aplicada1.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace AP1_ProyectoFinal_Arthea.Services;

public class PedidosService(
    IDbContextFactory<Contexto> contextFactory,
    UserManager<Usuarios> userManager,
    NotificacionesService notificacionesService
) : IServiceResult<Pedidos, int>
{
    private const decimal PorcentajeComisionArthea = 10m;

    public async Task<Result> Guardar(Pedidos pedido)
    {
        if (!await Existe(pedido.PedidoId))
            return Result.Success(await Insertar(pedido));

        return Result.Success(await Modificar(pedido));
    }

    private async Task<bool> Existe(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        return await contexto.Pedidos.AnyAsync(e => e.PedidoId == pedidoId);
    }

    public async Task<Result<Pedidos?>> ObtenerOCrearCarrito(string usuarioId)
    {
        var usuario = await userManager.FindByIdAsync(usuarioId);

        if (usuario == null || !usuario.Estado)
            return Result.Success<Pedidos?>(null);

        var esCliente = await userManager.IsInRoleAsync(usuario, "Cliente");
        var esAdministrador = await userManager.IsInRoleAsync(usuario, "Administrador");

        if (!esCliente && !esAdministrador)
            return Result.Success<Pedidos?>(null);

        await using var contexto = await contextFactory.CreateDbContextAsync();

        var cliente = await contexto.Clientes.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

        var carrito = await contexto.Pedidos
            .Include(p => p.PedidosDetalle)
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId && p.Estado == "Carrito");

        if (carrito == null && cliente != null)
        {
            carrito = await contexto.Pedidos
                .Include(p => p.PedidosDetalle)
                .FirstOrDefaultAsync(p => p.ClienteId == cliente.ClienteId && p.UsuarioId == null && p.Estado == "Carrito");

            if (carrito != null)
            {
                carrito.UsuarioId = usuarioId;
                await contexto.SaveChangesAsync();
            }
        }

        if (carrito != null)
            return Result.Success<Pedidos?>(carrito);

        carrito = new Pedidos
        {
            UsuarioId = usuarioId,
            ClienteId = cliente?.ClienteId,
            Fecha = DateTime.Now,
            Estado = "Carrito",
            EstadoPago = "Pendiente",
            Total = 0
        };

        contexto.Pedidos.Add(carrito);
        await contexto.SaveChangesAsync();

        return Result.Success<Pedidos?>(carrito);
    }

    public async Task<Result> ConfirmarCarrito(int pedidoId, string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync();

        var pedido = await contexto.Pedidos
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Referencias)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId && p.UsuarioId == usuarioId && p.Estado == "Carrito");

        if (pedido == null || !pedido.PedidosDetalle.Any() || !await ValidarDetalles(contexto, pedido))
            return Result.Success(false);

        var obras = pedido.PedidosDetalle.Where(d => d.ObraId.HasValue).ToList();
        var servicios = pedido.PedidosDetalle.Where(d => d.ServicioId.HasValue).ToList();
        var ahora = DateTime.Now;

        if (obras.Any() && servicios.Any())
        {
            var pedidoServicios = new Pedidos
            {
                UsuarioId = pedido.UsuarioId,
                ClienteId = pedido.ClienteId,
                Fecha = DateTime.Now,
                Estado = "Pendiente",
                EstadoPago = "Pendiente",
                FechaConfirmacion = ahora,
                FechaLimiteAprobacion = ahora.AddHours(24),
                Total = servicios.Sum(d => d.Subtotal)
            };

            contexto.Pedidos.Add(pedidoServicios);
            await contexto.SaveChangesAsync();

            foreach (var detalle in servicios)
            {
                detalle.PedidoId = pedidoServicios.PedidoId;
                detalle.Pedido = pedidoServicios;
                detalle.Estado = "Pendiente";
                detalle.FechaRespuesta = null;
                detalle.MotivoRechazo = null;
                detalle.FechaEntrega = null;
                detalle.FechaPrevistaLlegada = null;
                detalle.FechaLimiteReembolso = null;
                detalle.FechaCompletado = null;
            }

            pedido.Total = obras.Sum(d => d.Subtotal);
            pedido.Estado = "PendientePago";
        }
        else if (obras.Any())
        {
            pedido.Estado = "PendientePago";
        }
        else
        {
            pedido.Estado = "Pendiente";
        }

        pedido.EstadoPago = "Pendiente";
        pedido.FechaConfirmacion = ahora;
        pedido.FechaLimiteAprobacion = pedido.Estado == "Pendiente" ? ahora.AddHours(24) : default;

        foreach (var detalle in obras)
        {
            detalle.Estado = "Aprobado";
            detalle.FechaRespuesta = ahora;
            detalle.MotivoRechazo = null;
            detalle.FechaEntrega = null;
            detalle.FechaPrevistaLlegada = null;
            detalle.FechaLimiteReembolso = null;
            detalle.FechaCompletado = null;
        }

        foreach (var detalle in servicios)
        {
            detalle.Estado = "Pendiente";
            detalle.FechaRespuesta = null;
            detalle.MotivoRechazo = null;
            detalle.FechaEntrega = null;
            detalle.FechaPrevistaLlegada = null;
            detalle.FechaLimiteReembolso = null;
            detalle.FechaCompletado = null;
        }

        var confirmado = await contexto.SaveChangesAsync() > 0;

        if (confirmado)
        {
            await transaccion.CommitAsync();

            foreach (var detalle in servicios)
            {
                await NotificarSolicitudServicio(detalle);
            }

            if (servicios.Any())
            {
                var pedidoServiciosId = servicios.First().PedidoId;

                await Notificar(pedido.UsuarioId,
                    "Solicitud de servicios enviada",
                    $"Las solicitudes de servicios del pedido #{pedidoServiciosId} han sido enviadas. Los artistas disponen de 24 horas para responder.",
                    pedidoServiciosId);
            }

            if (obras.Any())
            {
                await NotificarPedidoPendientePago(pedido);
            }
        }

        return Result.Success(confirmado);
    }

    private async Task<bool> ValidarDetalles(Contexto contexto, Pedidos pedido)
    {
        if (string.IsNullOrWhiteSpace(pedido.UsuarioId))
            return false;

        var usuario = await contexto.Users.FirstOrDefaultAsync(u => u.Id == pedido.UsuarioId && u.Estado);

        if (usuario == null)
            return false;

        if (!await userManager.IsInRoleAsync(usuario, "Cliente"))
            return false;

        var cliente = await contexto.Clientes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.UsuarioId == pedido.UsuarioId);

        pedido.ClienteId = cliente?.ClienteId;

        foreach (var detalle in pedido.PedidosDetalle)
        {
            if (detalle.Cantidad <= 0 || detalle.ServicioId.HasValue == detalle.ObraId.HasValue)
                return false;

            if (detalle.ServicioId.HasValue && detalle.Cantidad != 1)
                return false;

            if (detalle.ObraId.HasValue)
            {
                var obra = await contexto.Obras.AsNoTracking()
                    .FirstOrDefaultAsync(o => o.ObraId == detalle.ObraId && o.Estado == "Disponible");

                if (obra == null)
                    return false;

                var cantidadSolicitada = pedido.PedidosDetalle
                    .Where(d => d.ObraId == obra.ObraId)
                    .Sum(d => d.Cantidad);

                if (cantidadSolicitada > obra.Cantidad)
                    return false;

                detalle.Precio = Convert.ToDouble(obra.Precio);
            }
            else
            {
                var servicio = await contexto.Servicios.AsNoTracking()
                    .FirstOrDefaultAsync(s => s.ServicioId == detalle.ServicioId);

                if (servicio == null || !servicio.Estado)
                    return false;

                if (string.IsNullOrWhiteSpace(detalle.Requerimientos))
                    return false;

                if (servicio.ModalidadEntrega != "Digital" && servicio.ModalidadEntrega != "Presencial")
                    return false;

                if (servicio.ModalidadEntrega == "Presencial" && string.IsNullOrWhiteSpace(detalle.DireccionEntrega))
                    return false;

                if (servicio.ModalidadEntrega == "Digital" && (string.IsNullOrWhiteSpace(detalle.MedioEntrega) || string.IsNullOrWhiteSpace(detalle.ContactoEntrega)))
                    return false;

                if (detalle.Referencias == null || detalle.Referencias.Count > 3 || detalle.Referencias.Any(r => string.IsNullOrWhiteSpace(r.Imagen)))
                    return false;

                detalle.Precio = Convert.ToDouble(servicio.Precio);
                detalle.ModalidadEntrega = servicio.ModalidadEntrega;
                detalle.GuiaRequerimientos = servicio.GuiaRequerimientos;
            }
        }

        pedido.Total = pedido.PedidosDetalle.Sum(d => d.Subtotal);
        return true;
    }

    private async Task<bool> Insertar(Pedidos pedido)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        if (!await ValidarDetalles(contexto, pedido))
            return false;

        pedido.Estado = "Pendiente";
        pedido.EstadoPago = "Pendiente";
        pedido.FechaLimiteAprobacion = default;
        pedido.FechaConfirmacion = null;
        pedido.FechaPago = null;
        pedido.Factura = null;
        pedido.Cliente = null;
        pedido.Usuario = null;

        foreach (var detalle in pedido.PedidosDetalle)
        {
            detalle.Estado = "Pendiente";
            detalle.FechaRespuesta = null;
            detalle.MotivoRechazo = null;
            detalle.FechaEntrega = null;
            detalle.FechaPrevistaLlegada = null;
            detalle.FechaLimiteReembolso = null;
            detalle.FechaCompletado = null;
            detalle.Servicio = null;
            detalle.Obra = null;
        }

        contexto.Pedidos.Add(pedido);
        return await contexto.SaveChangesAsync() > 0;
    }

    private async Task<bool> Modificar(Pedidos pedido)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedidoInicial = await contexto.Pedidos
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Referencias)
            .FirstOrDefaultAsync(p => p.PedidoId == pedido.PedidoId);

        if (pedidoInicial == null || pedidoInicial.Estado != "Pendiente" || pedidoInicial.EstadoPago != "Pendiente" || pedidoInicial.FechaConfirmacion != null)
            return false;

        if (!await ValidarDetalles(contexto, pedido))
            return false;

        contexto.RemoveRange(pedidoInicial.PedidosDetalle);

        pedidoInicial.Fecha = pedido.Fecha;
        pedidoInicial.ClienteId = pedido.ClienteId;
        pedidoInicial.UsuarioId = pedido.UsuarioId;
        pedidoInicial.Total = pedido.Total;

        pedidoInicial.PedidosDetalle = pedido.PedidosDetalle.Select(d => new PedidosDetalle
        {
            PedidoId = pedidoInicial.PedidoId,
            ServicioId = d.ServicioId,
            ObraId = d.ObraId,
            Cantidad = d.Cantidad,
            Precio = d.Precio,
            Requerimientos = d.Requerimientos,
            GuiaRequerimientos = d.GuiaRequerimientos,
            EnlaceReferencia = d.EnlaceReferencia,
            ModalidadEntrega = d.ModalidadEntrega,
            DireccionEntrega = d.DireccionEntrega,
            MedioEntrega = d.MedioEntrega,
            ContactoEntrega = d.ContactoEntrega,
            Estado = "Pendiente",
            FechaEntrega = null,
            FechaPrevistaLlegada = null,
            FechaLimiteReembolso = null,
            FechaCompletado = null,
            Referencias = d.Referencias.Select(r => new PedidosReferencias
            {
                Imagen = r.Imagen
            }).ToList()
        }).ToList();

        return await contexto.SaveChangesAsync() > 0;
    }

    public async Task<Result<Pedidos?>> Buscar(int pedidoId)
    {
        await FinalizarAprobaciones(pedidoId);

        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Pedidos
            .Include(p => p.Usuario)
            .Include(p => p.Cliente)
                .ThenInclude(c => c!.Usuario)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Referencias)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Servicio)
                    .ThenInclude(s => s!.Artista)
                        .ThenInclude(a => a!.Usuario)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Obra)
                    .ThenInclude(o => o!.Artista)
                        .ThenInclude(a => a!.Usuario)
            .Include(p => p.Factura)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId);
    }

    public async Task<Result> Eliminar(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos
            .Include(p => p.PedidosDetalle)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId);

        if (pedido == null || pedido.Estado != "Pendiente" || pedido.EstadoPago != "Pendiente" || pedido.FechaConfirmacion != null)
            return Result.Success(false);

        contexto.RemoveRange(pedido.PedidosDetalle);
        contexto.Pedidos.Remove(pedido);

        return Result.Success(await contexto.SaveChangesAsync() > 0);
    }

    public async Task<Result<List<Pedidos>>> GetList(Expression<Func<Pedidos, bool>> criterio)
    {
        await ActualizarVencidos();

        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Pedidos
            .Include(p => p.Usuario)
            .Include(p => p.Cliente)
                .ThenInclude(c => c!.Usuario)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Referencias)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Servicio)
                    .ThenInclude(s => s!.Artista)
                        .ThenInclude(a => a!.Usuario)
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Obra)
                    .ThenInclude(o => o!.Artista)
                        .ThenInclude(a => a!.Usuario)
            .Include(p => p.Factura)
            .Where(p => p.Estado != "Carrito")
            .Where(criterio)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Result> EnviarAprobacion(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync();

        var pedido = await contexto.Pedidos
            .Include(p => p.PedidosDetalle)
                .ThenInclude(d => d.Referencias)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId);

        if (pedido == null || pedido.Estado != "Pendiente" || pedido.EstadoPago != "Pendiente" || pedido.FechaConfirmacion != null)
            return Result.Success(false);

        if (!pedido.PedidosDetalle.Any() || !await ValidarDetalles(contexto, pedido))
            return Result.Success(false);

        var obras = pedido.PedidosDetalle.Where(d => d.ObraId.HasValue).ToList();
        var servicios = pedido.PedidosDetalle.Where(d => d.ServicioId.HasValue).ToList();
        var ahora = DateTime.Now;

        if (obras.Any() && servicios.Any())
        {
            var pedidoServicios = new Pedidos
            {
                UsuarioId = pedido.UsuarioId,
                ClienteId = pedido.ClienteId,
                Fecha = pedido.Fecha,
                Estado = "Pendiente",
                EstadoPago = "Pendiente",
                FechaConfirmacion = ahora,
                FechaLimiteAprobacion = ahora.AddHours(24),
                Total = servicios.Sum(d => d.Subtotal)
            };

            contexto.Pedidos.Add(pedidoServicios);
            await contexto.SaveChangesAsync();

            foreach (var detalle in servicios)
            {
                detalle.PedidoId = pedidoServicios.PedidoId;
                detalle.Pedido = pedidoServicios;
            }

            pedido.Total = obras.Sum(d => d.Subtotal);
            pedido.Estado = "PendientePago";
        }
        else if (obras.Any())
        {
            pedido.Estado = "PendientePago";
        }
        else
        {
            pedido.Estado = "Pendiente";
        }

        pedido.EstadoPago = "Pendiente";
        pedido.FechaConfirmacion = ahora;
        pedido.FechaLimiteAprobacion = pedido.Estado == "Pendiente" ? ahora.AddHours(24) : default;

        foreach (var detalle in obras)
        {
            detalle.Estado = "Aprobado";
            detalle.FechaRespuesta = ahora;
            detalle.MotivoRechazo = null;
            detalle.FechaEntrega = null;
            detalle.FechaPrevistaLlegada = null;
            detalle.FechaLimiteReembolso = null;
            detalle.FechaCompletado = null;
        }

        foreach (var detalle in servicios)
        {
            detalle.Estado = "Pendiente";
            detalle.FechaRespuesta = null;
            detalle.MotivoRechazo = null;
            detalle.FechaEntrega = null;
            detalle.FechaPrevistaLlegada = null;
            detalle.FechaLimiteReembolso = null;
            detalle.FechaCompletado = null;
        }

        var confirmado = await contexto.SaveChangesAsync() > 0;

        if (confirmado)
        {
            await transaccion.CommitAsync();

            foreach (var detalle in servicios)
            {
                await NotificarSolicitudServicio(detalle);
            }

            if (servicios.Any())
            {
                var pedidoServiciosId = servicios.First().PedidoId;

                await Notificar(pedido.UsuarioId,
                    "Solicitud de servicios enviada",
                    $"Las solicitudes de servicios del pedido #{pedidoServiciosId} han sido enviadas. Los artistas disponen de 24 horas para responder.",
                    pedidoServiciosId);
            }

            if (obras.Any())
            {
                await NotificarPedidoPendientePago(pedido);
            }
        }

        return Result.Success(confirmado);
    }

    public async Task<Result> AprobarDetalle(int detalleId, string usuarioId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var detalle = await contexto.PedidosDetalles
            .Include(d => d.Pedido)
                .ThenInclude(p => p!.PedidosDetalle)
            .FirstOrDefaultAsync(d => d.DetalleId == detalleId);

        if (detalle == null || !detalle.ServicioId.HasValue || detalle.Pedido is null || detalle.Pedido.Estado != "Pendiente" || detalle.Pedido.FechaConfirmacion == null || detalle.Estado != "Pendiente")
            return Result.Success(false);

        if (!await PuedeResponderDetalle(contexto, detalle, usuarioId))
            return Result.Success(false);

        if (DateTime.Now >= detalle.Pedido.FechaLimiteAprobacion)
        {
            await FinalizarAprobaciones(detalle.PedidoId);
            return Result.Success(false);
        }

        detalle.Estado = "Aprobado";
        detalle.FechaRespuesta = DateTime.Now;
        detalle.MotivoRechazo = null;

        var aprobado = await contexto.SaveChangesAsync() > 0;

        if (aprobado)
        {
            var informacion = await ObtenerInformacionDetalle(detalle);
            var responsable = await notificacionesService.ObtenerNombreUsuario(usuarioId);

            await Notificar(detalle.Pedido.UsuarioId,
                "Solicitud aprobada",
                $"Tu solicitud del servicio «{informacion.Articulo}» del artista {informacion.Artista} ha sido aprobada.",
                detalle.PedidoId);

            await NotificarAdministradores(
                "Solicitud aprobada",
                $"{responsable} ha aprobado la solicitud del servicio «{informacion.Articulo}» del artista {informacion.Artista}, realizada por el cliente {informacion.Cliente}. Pedido #{detalle.PedidoId}.",
                detalle.PedidoId);

            await FinalizarAprobaciones(detalle.PedidoId);
        }

        return Result.Success(aprobado);
    }

    public async Task<Result> RechazarDetalle(int detalleId, string usuarioId, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            return Result.Success(false);

        await using var contexto = await contextFactory.CreateDbContextAsync();

        var detalle = await contexto.PedidosDetalles
            .Include(d => d.Pedido)
                .ThenInclude(p => p!.PedidosDetalle)
            .FirstOrDefaultAsync(d => d.DetalleId == detalleId);

        if (detalle == null || !detalle.ServicioId.HasValue || detalle.Pedido is null || detalle.Pedido.Estado != "Pendiente" || detalle.Pedido.FechaConfirmacion == null || detalle.Estado != "Pendiente")
            return Result.Success(false);

        if (!await PuedeResponderDetalle(contexto, detalle, usuarioId))
            return Result.Success(false);

        if (DateTime.Now >= detalle.Pedido.FechaLimiteAprobacion)
        {
            await FinalizarAprobaciones(detalle.PedidoId);
            return Result.Success(false);
        }

        detalle.Estado = "Rechazado";
        detalle.MotivoRechazo = motivo.Trim();
        detalle.FechaRespuesta = DateTime.Now;

        var rechazado = await contexto.SaveChangesAsync() > 0;

        if (rechazado)
        {
            var informacion = await ObtenerInformacionDetalle(detalle);
            var responsable = await notificacionesService.ObtenerNombreUsuario(usuarioId);

            await Notificar(detalle.Pedido.UsuarioId,
                "Solicitud rechazada",
                $"Tu solicitud del servicio «{informacion.Articulo}» del artista {informacion.Artista} ha sido rechazada. Motivo: {detalle.MotivoRechazo}",
                detalle.PedidoId);

            await NotificarAdministradores(
                "Solicitud rechazada",
                $"{responsable} ha rechazado la solicitud de {informacion.Cliente} para el servicio «{informacion.Articulo}» del artista {informacion.Artista}. Pedido #{detalle.PedidoId}. Motivo: {detalle.MotivoRechazo}",
                detalle.PedidoId);

            await FinalizarAprobaciones(detalle.PedidoId);
        }

        return Result.Success(rechazado);
    }

    public async Task<Result> FinalizarAprobaciones(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos
            .Include(p => p.PedidosDetalle)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId);

        if (pedido == null || pedido.Estado != "Pendiente" || pedido.FechaConfirmacion == null)
            return Result.Success(false);

        var ahora = DateTime.Now;
        var servicios = pedido.PedidosDetalle.Where(d => d.ServicioId.HasValue).ToList();

        if (!servicios.Any())
            return Result.Success(false);

        bool vencido = ahora >= pedido.FechaLimiteAprobacion;
        bool todosRespondieron = servicios.All(d => d.Estado != "Pendiente");

        if (!vencido && !todosRespondieron)
            return Result.Success(false);

        if (vencido)
        {
            foreach (var detalle in servicios.Where(d => d.Estado == "Pendiente"))
            {
                detalle.Estado = "Vencido";
                detalle.FechaRespuesta = ahora;
            }
        }

        pedido.Total = pedido.PedidosDetalle
            .Where(d => d.Estado == "Aprobado")
            .Sum(d => d.Subtotal);

        if (pedido.Total > 0)
        {
            pedido.Estado = "PendientePago";
        }
        else
        {
            pedido.Estado = "Cancelado";
            pedido.FechaCancelacion = ahora;
            pedido.MotivoCancelacion = "Ningún servicio quedó aprobado";
        }

        var actualizado = await contexto.SaveChangesAsync() > 0;

        if (actualizado)
        {
            var cliente = await notificacionesService.ObtenerNombreUsuario(pedido.UsuarioId);

            foreach (var detalle in servicios.Where(d => d.Estado == "Vencido"))
            {
                var informacion = await ObtenerInformacionDetalle(detalle);

                await NotificarArtista(detalle,
                    "Solicitud vencida",
                    $"La solicitud de {informacion.Cliente} para tu servicio «{informacion.Articulo}» del pedido #{pedido.PedidoId} ha vencido.");

                await NotificarAdministradores(
                    "Solicitud vencida",
                    $"La solicitud del cliente {informacion.Cliente} para el servicio «{informacion.Articulo}» del artista {informacion.Artista} ha vencido sin respuesta. Pedido #{pedido.PedidoId}.",
                    pedido.PedidoId);
            }

            if (pedido.Estado == "PendientePago")
            {
                await NotificarPedidoPendientePago(pedido);
            }
            else if (pedido.Estado == "Cancelado")
            {
                await Notificar(pedido.UsuarioId,
                    "Pedido cancelado",
                    $"Tu pedido #{pedido.PedidoId} fue cancelado porque ningún servicio quedó aprobado.",
                    pedido.PedidoId);

                await NotificarAdministradores(
                    "Pedido cancelado",
                    $"El pedido #{pedido.PedidoId} del cliente {cliente} fue cancelado porque ningún servicio quedó aprobado.",
                    pedido.PedidoId);
            }
        }

        return Result.Success(actualizado);
    }

    public async Task<Result> ActualizarVencidos()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedidosIds = await contexto.Pedidos
            .Where(p => p.Estado == "Pendiente" && p.FechaConfirmacion != null && p.FechaLimiteAprobacion <= DateTime.Now)
            .Select(p => p.PedidoId)
            .ToListAsync();

        bool actualizado = false;

        foreach (var pedidoId in pedidosIds)
        {
            await FinalizarAprobaciones(pedidoId);
            actualizado = true;
        }

        return Result.Success(actualizado);
    }

    private async Task<Result> ConfirmarPago(int pedidoId)
    {
        await FinalizarAprobaciones(pedidoId);

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var pedido = await contexto.Pedidos
            .Include(p => p.PedidosDetalle)
            .Include(p => p.Factura)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId);

        if (pedido == null || pedido.Estado != "PendientePago" || pedido.EstadoPago != "Pendiente" || pedido.Factura != null)
            return Result.Success(false);

        var detallesAprobados = pedido.PedidosDetalle
            .Where(d => d.Estado == "Aprobado")
            .ToList();

        var total = detallesAprobados.Sum(d => d.Subtotal);

        if (total <= 0 || Math.Abs(total - pedido.Total) > 0.01)
            return Result.Success(false);

        var obrasSolicitadas = detallesAprobados
            .Where(d => d.ObraId.HasValue)
            .GroupBy(d => d.ObraId!.Value)
            .Select(g => new { ObraId = g.Key, Cantidad = g.Sum(d => d.Cantidad) })
            .ToList();

        foreach (var item in obrasSolicitadas)
        {
            var obra = await contexto.Obras.FirstOrDefaultAsync(o => o.ObraId == item.ObraId);

            if (obra == null || obra.Estado != "Disponible" || obra.Cantidad < item.Cantidad)
                return Result.Success(false);

            obra.Cantidad -= item.Cantidad;

            if (obra.Cantidad == 0)
                obra.Estado = "Vendida";
        }

        foreach (var detalle in detallesAprobados)
        {
            var subtotal = Math.Round(Convert.ToDecimal(detalle.Precio) * detalle.Cantidad, 2, MidpointRounding.AwayFromZero);

            detalle.PorcentajeComision = PorcentajeComisionArthea;
            detalle.MontoComision = Math.Round(subtotal * PorcentajeComisionArthea / 100m, 2, MidpointRounding.AwayFromZero);
            detalle.IngresoArtista = subtotal - detalle.MontoComision.Value;

            detalle.Estado = "EnProceso";
            detalle.FechaEntrega = null;
            detalle.FechaPrevistaLlegada = null;
            detalle.FechaLimiteReembolso = null;
            detalle.FechaCompletado = null;
        }

        pedido.Estado = "EnProceso";
        pedido.EstadoPago = "Pagado";
        pedido.FechaPago = DateTime.Now;

        pedido.Factura = new Facturas
        {
            Fecha = DateTime.Now,
            NumeroFactura = $"ART-{pedido.PedidoId:D6}-{Guid.NewGuid():N}",
            Total = total,
            Estado = "Pagada"
        };

        var pagado = await contexto.SaveChangesAsync() > 0;

        if (pagado)
        {
            await transaccion.CommitAsync();

            var cliente = await notificacionesService.ObtenerNombreUsuario(pedido.UsuarioId);

            await Notificar(pedido.UsuarioId,
                "Pago confirmado",
                $"El pago de tu pedido #{pedido.PedidoId} por RD$ {pedido.Total:N2} se ha registrado correctamente.",
                pedido.PedidoId);

            await NotificarAdministradores(
                "Pago confirmado",
                $"El cliente {cliente} ha realizado el pago del pedido #{pedido.PedidoId} por RD$ {pedido.Total:N2}.",
                pedido.PedidoId);

            foreach (var detalle in detallesAprobados)
            {
                var informacion = await ObtenerInformacionDetalle(detalle);

                await NotificarArtista(detalle,
                    "Nuevo pago recibido",
                    $"{cliente} ha realizado el pago de «{informacion.Articulo}» del pedido #{pedido.PedidoId}. Tu ingreso es de RD$ {detalle.IngresoArtista:N2}, después de aplicar la comisión de Arthea. Ya puedes proceder con su entrega.");

                await NotificarAdministradores(
                    "Venta registrada",
                    $"El cliente {cliente} ha adquirido «{informacion.Articulo}» del artista {informacion.Artista}. Pedido #{pedido.PedidoId}. Subtotal: RD$ {detalle.Subtotal:N2}. Comisión de Arthea: RD$ {detalle.MontoComision:N2}.",
                    pedido.PedidoId);
            }
        }

        return Result.Success(pagado);
    }

    public async Task<Result> MarcarEntregadoDetalle(int detalleId, string usuarioId, DateTime fechaPrevistaLlegada)
    {
        if (string.IsNullOrWhiteSpace(usuarioId) || fechaPrevistaLlegada.Date < DateTime.Today)
            return Result.Success(false);

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var detalle = await contexto.PedidosDetalles
            .Include(d => d.Pedido)
                .ThenInclude(p => p!.PedidosDetalle)
            .FirstOrDefaultAsync(d => d.DetalleId == detalleId);

        if (detalle == null || detalle.Pedido == null || detalle.Estado != "EnProceso" || detalle.Pedido.EstadoPago != "Pagado" || detalle.Pedido.Estado == "Cancelado")
            return Result.Success(false);

        if (!await PuedeResponderDetalle(contexto, detalle, usuarioId))
            return Result.Success(false);

        detalle.Estado = "Entregado";
        detalle.FechaEntrega = DateTime.Now;
        detalle.FechaPrevistaLlegada = fechaPrevistaLlegada.Date;
        detalle.FechaLimiteReembolso = CalcularFechaLimiteReembolso(fechaPrevistaLlegada);

        ActualizarEstadoPedido(detalle.Pedido);

        var entregado = await contexto.SaveChangesAsync() > 0;

        if (entregado)
        {
            await transaccion.CommitAsync();

            var informacion = await ObtenerInformacionDetalle(detalle);
            var responsable = await notificacionesService.ObtenerNombreUsuario(usuarioId);

            await Notificar(detalle.Pedido.UsuarioId,
                "Entrega registrada",
                $"Se ha registrado la entrega de «{informacion.Articulo}» del artista {informacion.Artista}. Fecha prevista de llegada: {detalle.FechaPrevistaLlegada.Value:dd/MM/yyyy}. Pedido #{detalle.PedidoId}.",
                detalle.PedidoId);

            await NotificarAdministradores(
                "Entrega registrada",
                $"{responsable} ha registrado la entrega de «{informacion.Articulo}» del artista {informacion.Artista} al cliente {informacion.Cliente}. Fecha prevista de llegada: {detalle.FechaPrevistaLlegada.Value:dd/MM/yyyy}. Pedido #{detalle.PedidoId}.",
                detalle.PedidoId);
        }

        return Result.Success(entregado);
    }

    public async Task<Result> ConfirmarRecepcionDetalle(int detalleId, string usuarioId)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            return Result.Success(false);

        var usuario = await userManager.FindByIdAsync(usuarioId);

        if (usuario == null || !usuario.Estado)
            return Result.Success(false);

        if (!await userManager.IsInRoleAsync(usuario, "Cliente") && !await userManager.IsInRoleAsync(usuario, "Administrador"))
            return Result.Success(false);

        await using var contexto = await contextFactory.CreateDbContextAsync();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var detalle = await contexto.PedidosDetalles
            .Include(d => d.Pedido)
                .ThenInclude(p => p!.PedidosDetalle)
            .FirstOrDefaultAsync(d => d.DetalleId == detalleId);

        if (detalle == null || detalle.Pedido == null || detalle.Estado != "Entregado" || detalle.Pedido.EstadoPago != "Pagado" || detalle.Pedido.Estado == "Cancelado" || detalle.Pedido.UsuarioId != usuarioId)
            return Result.Success(false);

        detalle.Estado = "Completado";
        detalle.FechaCompletado = DateTime.Now;

        ActualizarEstadoPedido(detalle.Pedido);

        var completado = await contexto.SaveChangesAsync() > 0;

        if (completado)
        {
            await transaccion.CommitAsync();

            var informacion = await ObtenerInformacionDetalle(detalle);

            await NotificarArtista(detalle,
                "Recepción confirmada",
                $"{informacion.Cliente} ha confirmado la recepción de «{informacion.Articulo}», correspondiente al pedido #{detalle.PedidoId}.");

            await NotificarAdministradores(
                "Recepción confirmada",
                $"El cliente {informacion.Cliente} ha confirmado la recepción de «{informacion.Articulo}» del artista {informacion.Artista}. Pedido #{detalle.PedidoId}.",
                detalle.PedidoId);
        }

        return Result.Success(completado);
    }

    private void ActualizarEstadoPedido(Pedidos pedido)
    {
        if (pedido.EstadoPago != "Pagado" || pedido.Estado == "Cancelado")
            return;

        var detalles = pedido.PedidosDetalle
            .Where(d => d.Estado != "Rechazado" && d.Estado != "Vencido" && d.Estado != "Reembolsado")
            .ToList();

        if (!detalles.Any())
            return;

        if (detalles.All(d => d.Estado == "Completado"))
        {
            pedido.Estado = "Completado";
            pedido.FechaRecepcion ??= DateTime.Now;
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

    public async Task<Result> Preparar(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos.FindAsync(pedidoId);

        if (pedido == null || pedido.Estado != "Pagado" || pedido.EstadoPago != "Pagado")
            return Result.Success(false);

        pedido.Estado = "EnProceso";

        return Result.Success(await contexto.SaveChangesAsync() > 0);
    }

    public async Task<Result> Enviar(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos.FindAsync(pedidoId);

        if (pedido == null || pedido.Estado != "EnProceso" || pedido.EstadoPago != "Pagado")
            return Result.Success(false);

        pedido.Estado = "Enviado";

        return Result.Success(await contexto.SaveChangesAsync() > 0);
    }

    public async Task<Result> Recibir(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos.FindAsync(pedidoId);

        if (pedido == null || pedido.Estado != "Enviado" || pedido.EstadoPago != "Pagado")
            return Result.Success(false);

        pedido.Estado = "Entregado";
        pedido.FechaRecepcion = DateTime.Now;

        return Result.Success(await contexto.SaveChangesAsync() > 0);
    }

    public async Task<Result> Completar(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos
            .Include(p => p.PedidosDetalle)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId);

        if (pedido == null || pedido.Estado != "Entregado" || pedido.EstadoPago != "Pagado")
            return Result.Success(false);

        var detalles = pedido.PedidosDetalle
            .Where(d => d.Estado != "Rechazado" && d.Estado != "Vencido")
            .ToList();

        if (!detalles.Any() || !detalles.All(d => d.Estado == "Completado"))
            return Result.Success(false);

        pedido.Estado = "Completado";
        pedido.FechaRecepcion = DateTime.Now;

        return Result.Success(await contexto.SaveChangesAsync() > 0);
    }

    public async Task<Result> Cancelar(int pedidoId, string motivo)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos.FindAsync(pedidoId);

        if (pedido == null || pedido.EstadoPago != "Pendiente" || (pedido.Estado != "Pendiente" && pedido.Estado != "PendientePago"))
            return Result.Success(false);

        if (string.IsNullOrWhiteSpace(motivo))
            return Result.Success(false);

        pedido.Estado = "Cancelado";
        pedido.FechaCancelacion = DateTime.Now;
        pedido.MotivoCancelacion = motivo.Trim();

        var cancelado = await contexto.SaveChangesAsync() > 0;

        if (cancelado)
        {
            var cliente = await notificacionesService.ObtenerNombreUsuario(pedido.UsuarioId);

            await Notificar(pedido.UsuarioId,
                "Pedido cancelado",
                $"Tu pedido #{pedido.PedidoId} ha sido cancelado. Motivo: {pedido.MotivoCancelacion}",
                pedido.PedidoId);

            await NotificarAdministradores(
                "Pedido cancelado",
                $"El pedido #{pedido.PedidoId} del cliente {cliente} ha sido cancelado. Motivo: {pedido.MotivoCancelacion}",
                pedido.PedidoId);
        }

        return Result.Success(cancelado);
    }

    public async Task<Result> ConfirmarReembolso(int pedidoId)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos.FindAsync(pedidoId);

        if (pedido == null || pedido.Estado != "Cancelado" || pedido.EstadoPago != "Pagado")
            return Result.Success(false);

        pedido.MontoReembolsado = pedido.Total;
        pedido.FechaReembolso = DateTime.Now;
        pedido.EstadoPago = "Reembolsado";

        var reembolsado = await contexto.SaveChangesAsync() > 0;

        if (reembolsado)
        {
            var cliente = await notificacionesService.ObtenerNombreUsuario(pedido.UsuarioId);

            await Notificar(pedido.UsuarioId,
                "Reembolso confirmado",
                $"Se ha registrado el reembolso de tu pedido #{pedido.PedidoId} por RD$ {pedido.MontoReembolsado:N2}.",
                pedido.PedidoId);

            await NotificarAdministradores(
                "Reembolso confirmado",
                $"Se ha registrado un reembolso de RD$ {pedido.MontoReembolsado:N2} al cliente {cliente}, correspondiente al pedido #{pedido.PedidoId}.",
                pedido.PedidoId);
        }

        return Result.Success(reembolsado);
    }

    private async Task<bool> PuedeResponderDetalle(Contexto contexto, PedidosDetalle detalle, string usuarioId)
    {
        var usuario = await userManager.FindByIdAsync(usuarioId);

        if (usuario == null || !usuario.Estado)
            return false;

        if (await userManager.IsInRoleAsync(usuario, "Administrador"))
            return true;

        if (!await userManager.IsInRoleAsync(usuario, "Artista"))
            return false;

        if (detalle.ObraId.HasValue)
            return await contexto.Obras.AnyAsync(o => o.ObraId == detalle.ObraId && o.Artista!.UsuarioId == usuarioId);

        if (detalle.ServicioId.HasValue)
            return await contexto.Servicios.AnyAsync(s => s.ServicioId == detalle.ServicioId && s.Artista!.UsuarioId == usuarioId);

        return false;
    }

    public async Task<bool> ConfirmarPagoComprador(int pedidoId, string usuarioId)
    {
        if (pedidoId <= 0 || string.IsNullOrWhiteSpace(usuarioId))
            return false;

        var usuario = await userManager.FindByIdAsync(usuarioId);

        if (usuario == null || !usuario.Estado)
            return false;

        if (!await userManager.IsInRoleAsync(usuario, "Cliente"))
            return false;

        await using (var contexto = await contextFactory.CreateDbContextAsync())
        {
            var autorizado = await contexto.Pedidos.AsNoTracking().AnyAsync(p =>
                p.PedidoId == pedidoId &&
                p.UsuarioId == usuarioId &&
                p.Estado == "PendientePago" &&
                p.EstadoPago == "Pendiente" &&
                p.Total > 0);

            if (!autorizado)
                return false;
        }

        await ConfirmarPago(pedidoId);

        await using var verificacion = await contextFactory.CreateDbContextAsync();

        return await verificacion.Pedidos.AsNoTracking().AnyAsync(p =>
            p.PedidoId == pedidoId &&
            p.UsuarioId == usuarioId &&
            p.EstadoPago == "Pagado" &&
            p.Factura != null);
    }

    public async Task<List<PedidoCliente>> GetPedidosCliente(string usuarioId)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            return new();

        var resultado = await GetList(p => p.UsuarioId == usuarioId && p.FechaConfirmacion != null);

        return (resultado.Value ?? new())
            .SelectMany(p => p.PedidosDetalle.Select(d => new PedidoCliente
            {
                PedidoId = p.PedidoId,
                DetalleId = d.DetalleId,
                Fecha = p.Fecha,
                Articulo = d.ObraId.HasValue ? d.Obra?.Titulo ?? "Obra no disponible" : d.Servicio?.Nombre ?? "Servicio no disponible",
                Tipo = d.ObraId.HasValue ? "Obra" : "Servicio",
                Cantidad = d.Cantidad,
                Precio = Convert.ToDecimal(d.Precio),
                Subtotal = Convert.ToDecimal(d.Subtotal),
                Estado = d.Estado,
                EstadoPago = p.EstadoPago,
                EstadoPedido = p.Estado,
                Requerimientos = d.Requerimientos,
                ModalidadEntrega = d.ModalidadEntrega,
                DireccionEntrega = d.DireccionEntrega,
                MedioEntrega = d.MedioEntrega,
                ContactoEntrega = d.ContactoEntrega,
                FechaPago = p.FechaPago,
                FechaEntrega = d.FechaEntrega,
                FechaPrevistaLlegada = d.FechaPrevistaLlegada,
                FechaLimiteReembolso = d.FechaLimiteReembolso,
                FechaCompletado = d.FechaCompletado
            }))
            .OrderByDescending(p => p.Fecha)
            .ThenByDescending(p => p.PedidoId)
            .ToList();
    }

    public async Task<List<Usuarios>> GetCompradores()
    {
        var clientes = await userManager.GetUsersInRoleAsync("Cliente");

        return clientes
            .Where(u => u.Estado)
            .OrderBy(u => u.Nombres)
            .ThenBy(u => u.Apellidos)
            .ToList();
    }

    public async Task<List<Obras>> GetObrasDisponibles()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        return await contexto.Obras
            .AsNoTracking()
            .Include(o => o.Artista).ThenInclude(a => a!.Usuario)
            .Where(o => o.Estado == "Disponible" && o.Cantidad > 0)
            .OrderBy(o => o.Titulo)
            .ToListAsync();
    }

    private async Task<string?> ObtenerUsuarioArtista(PedidosDetalle detalle)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        if (detalle.ServicioId.HasValue)
        {
            return await contexto.Servicios
                .Where(s => s.ServicioId == detalle.ServicioId)
                .Select(s => s.Artista!.UsuarioId)
                .FirstOrDefaultAsync();
        }

        if (detalle.ObraId.HasValue)
        {
            return await contexto.Obras
                .Where(o => o.ObraId == detalle.ObraId)
                .Select(o => o.Artista!.UsuarioId)
                .FirstOrDefaultAsync();
        }

        return null;
    }

    private async Task Notificar(string? usuarioId, string titulo, string mensaje, int pedidoId)
    {
        try
        {
            await notificacionesService.Enviar(usuarioId, titulo, mensaje, pedidoId);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar notificación: {ex.Message}");
        }
    }

    private async Task NotificarArtista(PedidosDetalle detalle, string titulo, string mensaje)
    {
        try
        {
            var usuarioId = await ObtenerUsuarioArtista(detalle);

            await Notificar(usuarioId, titulo, mensaje, detalle.PedidoId);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al notificar al artista: {ex.Message}");
        }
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

    public DateTime CalcularFechaLimiteReembolso(DateTime fechaLlegada)
    {
        var fecha = fechaLlegada.Date;
        int diasLaborables = 0;

        while (diasLaborables < 7)
        {
            fecha = fecha.AddDays(1);

            var dia = fecha.ToString("dddd", new System.Globalization.CultureInfo("es-DO"));

            if (dia != "sábado" && dia != "domingo")
                diasLaborables++;
        }

        return fecha;
    }

    public bool DentroDelPlazoReembolso(DateTime fechaLlegada, DateTime fechaLimite)
    {
        return DateTime.Today >= fechaLlegada.Date && DateTime.Today <= fechaLimite.Date;
    }

    private async Task<(string Cliente, string Artista, string Articulo)> ObtenerInformacionDetalle(PedidosDetalle detalle)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var pedido = await contexto.Pedidos.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PedidoId == detalle.PedidoId);

        var cliente = await notificacionesService.ObtenerNombreUsuario(pedido?.UsuarioId);
        var artistaId = await ObtenerUsuarioArtista(detalle);
        var artista = await notificacionesService.ObtenerNombreUsuario(artistaId);

        string articulo = "Artículo";

        if (detalle.ObraId.HasValue)
        {
            articulo = await contexto.Obras.AsNoTracking()
                .Where(o => o.ObraId == detalle.ObraId)
                .Select(o => o.Titulo)
                .FirstOrDefaultAsync() ?? "Obra de arte";
        }
        else if (detalle.ServicioId.HasValue)
        {
            articulo = await contexto.Servicios.AsNoTracking()
                .Where(s => s.ServicioId == detalle.ServicioId)
                .Select(s => s.Nombre)
                .FirstOrDefaultAsync() ?? "Servicio artístico";
        }

        return (cliente, artista, articulo);
    }

    private async Task NotificarSolicitudServicio(PedidosDetalle detalle)
    {
        var informacion = await ObtenerInformacionDetalle(detalle);

        await NotificarArtista(detalle,
            "Nueva solicitud de servicio",
            $"{informacion.Cliente} ha solicitado tu servicio «{informacion.Articulo}» en el pedido #{detalle.PedidoId}. Tienes 24 horas para responder.");

        await NotificarAdministradores(
            "Nueva solicitud de servicio",
            $"El cliente {informacion.Cliente} ha solicitado el servicio «{informacion.Articulo}» del artista {informacion.Artista}, correspondiente al pedido #{detalle.PedidoId}.",
            detalle.PedidoId);
    }

    private async Task NotificarPedidoPendientePago(Pedidos pedido)
    {
        var cliente = await notificacionesService.ObtenerNombreUsuario(pedido.UsuarioId);

        await Notificar(pedido.UsuarioId,
            "Pedido pendiente de pago",
            $"Tu pedido #{pedido.PedidoId} está disponible para realizar el pago por RD$ {pedido.Total:N2}.",
            pedido.PedidoId);

        await NotificarAdministradores(
            "Pedido pendiente de pago",
            $"El pedido #{pedido.PedidoId} del cliente {cliente} está pendiente de pago por un total de RD$ {pedido.Total:N2}.",
            pedido.PedidoId);
    }
}
