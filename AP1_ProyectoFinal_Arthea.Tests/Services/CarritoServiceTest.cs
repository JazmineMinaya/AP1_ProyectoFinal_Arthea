using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class CarritoServiceTests
{
    private static IHttpContextAccessor CrearHttpContextAccessor(string usuarioId, string rol = "Cliente")
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuarioId),
            new Claim(ClaimTypes.Role, rol)
        };
        var identidad = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identidad);

        return new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    private static async Task<(Usuarios UsuarioCliente, Pedidos PedidoCarrito, Obras Obra, Servicios Servicio)> SembrarEscenarioCarritoAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();

        var uCliente = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cliente_{Guid.NewGuid():N}@arthea.com",
            Email = $"cliente_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Laura",
            Apellidos = "Méndez"
        };
        var uArtista = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"artista_{Guid.NewGuid():N}@arthea.com",
            Email = $"artista_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Marcos",
            Apellidos = "Vega"
        };
        ctx.Users.AddRange(uCliente, uArtista);

        var artista = new Artistas
        {
            UsuarioId = uArtista.Id,
            Telefono = "8095550199",
            Disciplina = "Ilustración",
            Biografia = "Artista digital"
        };
        ctx.Artistas.Add(artista);
        await ctx.SaveChangesAsync();

        var obra = new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Horizonte Azul",
            Categoria = "Pintura",
            Tecnica = "Acrílico",
            Descripcion = "Obra original",
            Precio = 5000m,
            Cantidad = 3,
            Estado = "Disponible"
        };

        var servicio = new Servicios
        {
            ArtistaId = artista.ArtistaId,
            Nombre = "Retrato Digital Personalizado",
            Categoria = "Ilustración",
            Descripcion = "Entrega en alta resolución",
            Precio = 2500m,
            ModalidadEntrega = "Digital",
            GuiaRequerimientos = "Adjuntar foto de referencia",
            Estado = true
        };
        ctx.Obras.Add(obra);
        ctx.Servicios.Add(servicio);

        var pedidoCarrito = new Pedidos
        {
            UsuarioId = uCliente.Id,
            Estado = "Carrito",
            Total = 0
        };
        ctx.Pedidos.Add(pedidoCarrito);
        await ctx.SaveChangesAsync();

        return (uCliente, pedidoCarrito, obra, servicio);
    }

    [Fact]
    public async Task Guardar_ObraEnCarrito_DebeInsertarYAcumularCantidadYTotal()
    {
        await using var factory = new SqliteContextFactory();
        var (uCliente, pedidoCarrito, obra, _) = await SembrarEscenarioCarritoAsync(factory);
        var accessor = CrearHttpContextAccessor(uCliente.Id);
        var service = new CarritoService(factory, accessor);

        var notificado = false;
        service.OnChange += () => notificado = true;

        var res1 = await service.Guardar(new PedidosDetalle
        {
            PedidoId = pedidoCarrito.PedidoId,
            ObraId = obra.ObraId,
            Cantidad = 1
        });
        Assert.True(res1.IsSuccess);
        Assert.True(notificado);

        // Agregar la misma obra nuevamente debe acumular cantidad (1 + 2 = 3) sin duplicar fila
        var res2 = await service.Guardar(new PedidosDetalle
        {
            PedidoId = pedidoCarrito.PedidoId,
            ObraId = obra.ObraId,
            Cantidad = 2
        });
        Assert.True(res2.IsSuccess);

        var lista = await service.GetList(d => d.PedidoId == pedidoCarrito.PedidoId);
        Assert.Single(lista.Value!);
        Assert.Equal(3, lista.Value![0].Cantidad);
        Assert.Equal(3, await service.Cantidad(pedidoCarrito.PedidoId));
        Assert.Equal(15000, await service.Total(pedidoCarrito.PedidoId));
    }

    [Fact]
    public async Task Guardar_ServicioConReferencias_DebeInsertarYModificarCorrectamente()
    {
        await using var factory = new SqliteContextFactory();
        var (uCliente, pedidoCarrito, _, servicio) = await SembrarEscenarioCarritoAsync(factory);
        var accessor = CrearHttpContextAccessor(uCliente.Id);
        var service = new CarritoService(factory, accessor);

        var detalleServicio = new PedidosDetalle
        {
            PedidoId = pedidoCarrito.PedidoId,
            ServicioId = servicio.ServicioId,
            Cantidad = 1,
            Requerimientos = "Fondo pastel",
            MedioEntrega = "Correo electrónico",
            ContactoEntrega = "laura@arthea.com",
            Referencias =
            [
                new PedidosReferencias { Imagen = "/uploads/ref1.png" }
            ]
        };

        var resInsertar = await service.Guardar(detalleServicio);
        Assert.True(resInsertar.IsSuccess);

        var guardado = (await service.GetList(d => d.ServicioId == servicio.ServicioId)).Value!.First();
        Assert.Single(guardado.Referencias);

        // Modificar detalle existente sin alterar la cantidad del servicio
        guardado.Cantidad = 1;
        guardado.Requerimientos = "Fondo oscuro actualizado";
        guardado.Referencias =
        [
            new PedidosReferencias { Imagen = "/uploads/ref2.png" },
        new PedidosReferencias { Imagen = "/uploads/ref3.png" }
        ];

        var resModificar = await service.Guardar(guardado);
        Assert.True(resModificar.IsSuccess);

        var buscado = await service.Buscar(guardado.DetalleId);
        Assert.NotNull(buscado.Value);
        Assert.Equal(1, buscado.Value!.Cantidad);
        Assert.Equal("Fondo oscuro actualizado", buscado.Value.Requerimientos);
        Assert.Equal(2, buscado.Value.Referencias.Count);
        Assert.Equal(2500, await service.Total(pedidoCarrito.PedidoId));
    }

    [Fact]
    public async Task EliminarYLimpiar_CarritoConItems_DebeVaciarYRecalcularTotal()
    {
        await using var factory = new SqliteContextFactory();
        var (uCliente, pedidoCarrito, obra, servicio) = await SembrarEscenarioCarritoAsync(factory);
        var accessor = CrearHttpContextAccessor(uCliente.Id);
        var service = new CarritoService(factory, accessor);

        await service.Guardar(new PedidosDetalle
        {
            PedidoId = pedidoCarrito.PedidoId,
            ObraId = obra.ObraId,
            Cantidad = 1
        });
        await service.Guardar(new PedidosDetalle
        {
            PedidoId = pedidoCarrito.PedidoId,
            ServicioId = servicio.ServicioId,
            Cantidad = 1,
            Requerimientos = "Estilo realista",
            MedioEntrega = "WhatsApp",
            ContactoEntrega = "8095550101"
        });

        var items = (await service.GetList(d => d.PedidoId == pedidoCarrito.PedidoId)).Value!;
        Assert.Equal(2, items.Count);

        var resEliminar = await service.Eliminar(items[0].DetalleId);
        Assert.True(resEliminar.IsSuccess);
        Assert.Equal(1, await service.Cantidad(pedidoCarrito.PedidoId));

        var resLimpiar = await service.Limpiar(pedidoCarrito.PedidoId);
        Assert.True(resLimpiar.IsSuccess);
        Assert.Equal(0, await service.Cantidad(pedidoCarrito.PedidoId));
        Assert.Equal(0, await service.Total(pedidoCarrito.PedidoId));
    }
}
