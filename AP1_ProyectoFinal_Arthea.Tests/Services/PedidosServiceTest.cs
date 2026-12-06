using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class PedidosServiceTests
{
    private sealed class FakeNotificacionesTiempoReal : INotificacionesTiempoReal
    {
        public List<string> Notificados { get; } = [];
        public Task Enviar(string usuarioId)
        {
            Notificados.Add(usuarioId);
            return Task.CompletedTask;
        }
    }

    private static UserManager<Usuarios> CrearUserManager(Contexto contexto)
    {
        var store = new UserStore<Usuarios, IdentityRole, Contexto, string>(contexto);
        var options = Options.Create(new IdentityOptions());
        var hasher = new PasswordHasher<Usuarios>();
        var validators = new IUserValidator<Usuarios>[] { new UserValidator<Usuarios>() };
        var pwdValidators = new IPasswordValidator<Usuarios>[] { new PasswordValidator<Usuarios>() };
        var normalizer = new UpperInvariantLookupNormalizer();
        var describer = new IdentityErrorDescriber();

        return new UserManager<Usuarios>(
            store, options, hasher, validators, pwdValidators,
            normalizer, describer, null!, NullLogger<UserManager<Usuarios>>.Instance);
    }

    private static async Task<(
        PedidosService Service,
        Usuarios ClienteUsuario,
        Usuarios ArtistaUsuario,
        Obras Obra,
        Servicios Servicio
    )> PrepararEntornoAsync(SqliteContextFactory factory)
    {
        var contextoIdentity = factory.CreateDbContext();
        var userManager = CrearUserManager(contextoIdentity);

        // Sembrar roles
        foreach (var rol in new[] { "Cliente", "Artista", "Administrador" })
        {
            if (!contextoIdentity.Roles.Any(r => r.Name == rol))
            {
                contextoIdentity.Roles.Add(new IdentityRole
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = rol,
                    NormalizedName = rol.ToUpperInvariant()
                });
            }
        }
        await contextoIdentity.SaveChangesAsync();

        var clienteUsuario = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cli_{Guid.NewGuid():N}@arthea.com",
            Email = $"cli_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Laura",
            Apellidos = "Méndez",
            Estado = true
        };
        await userManager.CreateAsync(clienteUsuario, "Arthea2026*");
        await userManager.AddToRoleAsync(clienteUsuario, "Cliente");

        var artistaUsuario = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"art_{Guid.NewGuid():N}@arthea.com",
            Email = $"art_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Carlos",
            Apellidos = "Ruiz",
            Estado = true
        };
        await userManager.CreateAsync(artistaUsuario, "Arthea2026*");
        await userManager.AddToRoleAsync(artistaUsuario, "Artista");

        var cliente = new Clientes
        {
            UsuarioId = clienteUsuario.Id,
            Telefono = "8095550101",
            Direccion = "Santo Domingo"
        };
        var artista = new Artistas
        {
            UsuarioId = artistaUsuario.Id,
            Telefono = "8095550202",
            Disciplina = "Pintura",
            Biografia = "Artista visual"
        };
        contextoIdentity.Clientes.Add(cliente);
        contextoIdentity.Artistas.Add(artista);
        await contextoIdentity.SaveChangesAsync();

        var obra = new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Sol de Quisqueya",
            Categoria = "Pintura",
            Tecnica = "Óleo",
            Descripcion = "Lienzo original",
            Precio = 10000m,
            Cantidad = 1,
            Estado = "Disponible"
        };

        var servicio = new Servicios
        {
            ArtistaId = artista.ArtistaId,
            Nombre = "Retrato Personalizado",
            Categoria = "Ilustración",
            Descripcion = "Ilustración digital",
            Precio = 3000m,
            ModalidadEntrega = "Digital",
            GuiaRequerimientos = "Enviar foto clara",
            Estado = true
        };
        contextoIdentity.Obras.Add(obra);
        contextoIdentity.Servicios.Add(servicio);
        await contextoIdentity.SaveChangesAsync();

        var notificaciones = new NotificacionesService(factory, new FakeNotificacionesTiempoReal());
        var service = new PedidosService(factory, userManager, notificaciones);

        return (service, clienteUsuario, artistaUsuario, obra, servicio);
    }

    [Fact]
    public async Task ObtenerOCrearCarrito_ClienteActivo_DebeCrearUnaSolaVezYReutilizar()
    {
        await using var factory = new SqliteContextFactory();
        var (service, clienteUsuario, _, _, _) = await PrepararEntornoAsync(factory);

        var res1 = await service.ObtenerOCrearCarrito(clienteUsuario.Id);
        Assert.True(res1.IsSuccess);
        Assert.NotNull(res1.Value);
        Assert.Equal("Carrito", res1.Value!.Estado);

        var res2 = await service.ObtenerOCrearCarrito(clienteUsuario.Id);
        Assert.Equal(res1.Value.PedidoId, res2.Value!.PedidoId);
    }

    [Fact]
    public async Task FlujoCompleto_Obra_ConfirmarCarritoPagarEntregarYCompletar_DebeVenderObraYGenerarFactura()
    {
        await using var factory = new SqliteContextFactory();
        var (service, clienteUsuario, artistaUsuario, obra, _) = await PrepararEntornoAsync(factory);

        var carrito = (await service.ObtenerOCrearCarrito(clienteUsuario.Id)).Value!;
        await using (var ctx = await factory.CreateDbContextAsync())
        {
            ctx.PedidosDetalles.Add(new PedidosDetalle
            {
                PedidoId = carrito.PedidoId,
                ObraId = obra.ObraId,
                Cantidad = 1,
                Precio = Convert.ToDouble(obra.Precio),
                Estado = "Pendiente"
            });
            await ctx.SaveChangesAsync();
        }

        // 1. Confirmar carrito con obra -> pasa directo a PendientePago
        var resConfirmar = await service.ConfirmarCarrito(carrito.PedidoId, clienteUsuario.Id);
        Assert.True(resConfirmar.IsSuccess);

        var trasConfirmar = (await service.Buscar(carrito.PedidoId)).Value!;
        Assert.Equal("PendientePago", trasConfirmar.Estado);
        Assert.Equal(10000, trasConfirmar.Total);

        // 2. Confirmar pago del comprador -> descuenta obra (Cantidad = 0, Estado = "Vendida") y emite Factura
        var pagado = await service.ConfirmarPagoComprador(carrito.PedidoId, clienteUsuario.Id);
        Assert.True(pagado);

        var trasPago = (await service.Buscar(carrito.PedidoId)).Value!;
        Assert.Equal("Pagado", trasPago.EstadoPago);
        Assert.Equal("EnProceso", trasPago.Estado);
        Assert.NotNull(trasPago.Factura);
        Assert.Equal(10000, trasPago.Factura!.Total);

        await using (var ctxCheck = await factory.CreateDbContextAsync())
        {
            var obraBd = await ctxCheck.Obras.FindAsync(obra.ObraId);
            Assert.Equal(0, obraBd!.Cantidad);
            Assert.Equal("Vendida", obraBd.Estado);
        }

        // 3. Artista marca entregado y Cliente confirma recepción -> Pedido pasa a Completado
        var detalleId = trasPago.PedidosDetalle.First().DetalleId;

        var resEntregado = await service.MarcarEntregadoDetalle(detalleId, artistaUsuario.Id, DateTime.Today);
        Assert.True(resEntregado.IsSuccess);

        var resRecepcion = await service.ConfirmarRecepcionDetalle(detalleId, clienteUsuario.Id);
        Assert.True(resRecepcion.IsSuccess);

        var final = (await service.Buscar(carrito.PedidoId)).Value!;
        Assert.Equal("Completado", final.Estado);
    }

    [Fact]
    public async Task FlujoServicio_GuardarAprobarDetalleYCancelaSiSeRechazaTodo_DebeFuncionar()
    {
        await using var factory = new SqliteContextFactory();
        var (service, clienteUsuario, artistaUsuario, _, servicio) = await PrepararEntornoAsync(factory);

        // Insertar pedido directo de servicio
        var pedido = new Pedidos
        {
            UsuarioId = clienteUsuario.Id,
            Fecha = DateTime.Now,
            PedidosDetalle =
            [
                new PedidosDetalle
                {
                    ServicioId = servicio.ServicioId,
                    Cantidad = 1,
                    Requerimientos = "Fondo claro estilo acuarela",
                    MedioEntrega = "Correo electrónico",
                    ContactoEntrega = "laura@arthea.com",
                    Referencias = [new PedidosReferencias { Imagen = "/uploads/ref.png" }]
                }
            ]
        };

        var resGuardar = await service.Guardar(pedido);
        Assert.True(resGuardar.IsSuccess);
        Assert.True(pedido.PedidoId > 0);

        // Enviar a aprobación del artista
        var resEnviar = await service.EnviarAprobacion(pedido.PedidoId);
        Assert.True(resEnviar.IsSuccess);

        var enAprobacion = (await service.Buscar(pedido.PedidoId)).Value!;
        var detalleId = enAprobacion.PedidosDetalle.First().DetalleId;

        // Artista aprueba el servicio -> pedido pasa automáticamente a PendientePago
        var resAprobar = await service.AprobarDetalle(detalleId, artistaUsuario.Id);
        Assert.True(resAprobar.IsSuccess);

        var aprobado = (await service.Buscar(pedido.PedidoId)).Value!;
        Assert.Equal("PendientePago", aprobado.Estado);
        Assert.Equal(3000, aprobado.Total);

        // Cancelar pedido antes de pagar
        var resCancelar = await service.Cancelar(pedido.PedidoId, "El cliente solicitó cancelar antes del pago");
        Assert.True(resCancelar.IsSuccess);

        var cancelado = (await service.Buscar(pedido.PedidoId)).Value!;
        Assert.Equal("Cancelado", cancelado.Estado);
    }

    [Fact]
    public async Task GetListYEliminar_PedidoPendienteSinConfirmar_DebeListarYEliminar()
    {
        await using var factory = new SqliteContextFactory();
        var (service, clienteUsuario, _, _, servicio) = await PrepararEntornoAsync(factory);

        var pedido = new Pedidos
        {
            UsuarioId = clienteUsuario.Id,
            Fecha = DateTime.Now,
            PedidosDetalle =
            [
                new PedidosDetalle
                {
                    ServicioId = servicio.ServicioId,
                    Cantidad = 1,
                    Requerimientos = "Boceto inicial",
                    MedioEntrega = "WhatsApp",
                    ContactoEntrega = "8095550101"
                }
            ]
        };
        await service.Guardar(pedido);

        var lista = await service.GetList(p => p.UsuarioId == clienteUsuario.Id);
        Assert.True(lista.IsSuccess);
        Assert.Single(lista.Value!);

        var resEliminar = await service.Eliminar(pedido.PedidoId);
        var trasEliminar = await service.Buscar(pedido.PedidoId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(trasEliminar.Value);
    }
}
