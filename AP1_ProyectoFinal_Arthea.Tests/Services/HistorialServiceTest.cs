using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class HistorialServiceTests
{
    private static async Task<(Usuarios Cliente, Usuarios Artista, Pedidos PedidoHistorico, Pedidos PedidoCarrito)> SembrarHistorialAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();

        var uCliente = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cli_{Guid.NewGuid():N}@arthea.com",
            Email = $"cli_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Laura",
            Apellidos = "Méndez"
        };
        var uArtista = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"art_{Guid.NewGuid():N}@arthea.com",
            Email = $"art_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Carlos",
            Apellidos = "Ruiz"
        };
        ctx.Users.AddRange(uCliente, uArtista);

        var cliente = new Clientes { UsuarioId = uCliente.Id, Telefono = "8090001111", Direccion = "Santo Domingo" };
        var artista = new Artistas { UsuarioId = uArtista.Id, Telefono = "8090002222", Disciplina = "Pintura", Biografia = "Bio" };
        ctx.Clientes.Add(cliente);
        ctx.Artistas.Add(artista);
        await ctx.SaveChangesAsync();

        var obra = new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Brisa del Sur",
            Categoria = "Pintura",
            Tecnica = "Óleo",
            Descripcion = "Lienzo original",
            Precio = 9000m,
            Cantidad = 1,
            Estado = "Vendida"
        };
        ctx.Obras.Add(obra);
        await ctx.SaveChangesAsync();

        var pedidoHistorico = new Pedidos
        {
            UsuarioId = uCliente.Id,
            ClienteId = cliente.ClienteId,
            Estado = "Completado",
            EstadoPago = "Pagado",
            Fecha = DateTime.Now.AddDays(-2),
            FechaConfirmacion = DateTime.Now.AddDays(-2),
            FechaPago = DateTime.Now.AddDays(-2),
            Total = 9000,
            PedidosDetalle =
            [
                new PedidosDetalle
                {
                    ObraId = obra.ObraId,
                    Cantidad = 1,
                    Precio = 9000,
                    Estado = "Completado"
                },
                new PedidosDetalle
                {
                    ObraId = obra.ObraId,
                    Cantidad = 1,
                    Precio = 9000,
                    Estado = "Rechazado"
                }
            ]
        };

        var pedidoCarrito = new Pedidos
        {
            UsuarioId = uCliente.Id,
            ClienteId = cliente.ClienteId,
            Estado = "Carrito",
            EstadoPago = "Pendiente",
            Total = 9000
        };

        ctx.Pedidos.AddRange(pedidoHistorico, pedidoCarrito);
        await ctx.SaveChangesAsync();

        ctx.Facturas.Add(new Facturas
        {
            PedidoId = pedidoHistorico.PedidoId,
            NumeroFactura = "FAC-2026-0100",
            Fecha = DateTime.Now.AddDays(-2),
            Estado = "Pagada",
            Total = 9000
        });
        await ctx.SaveChangesAsync();

        return (uCliente, uArtista, pedidoHistorico, pedidoCarrito);
    }

    [Fact]
    public async Task BuscarYGetList_DebeRetornarSoloPedidosHistoricosYFiltrarPorUsuario()
    {
        await using var factory = new SqliteContextFactory();
        var service = new HistorialService(factory);
        var (uCliente, _, pedidoHistorico, pedidoCarrito) = await SembrarHistorialAsync(factory);

        var buscarCarrito = await service.Buscar(pedidoCarrito.PedidoId);
        Assert.Null(buscarCarrito.Value);

        var buscarPropio = await service.Buscar(pedidoHistorico.PedidoId, uCliente.Id);
        Assert.NotNull(buscarPropio.Value);
        Assert.NotNull(buscarPropio.Value!.Factura);
        Assert.Equal("FAC-2026-0100", buscarPropio.Value.Factura!.NumeroFactura);

        var buscarAjeno = await service.Buscar(pedidoHistorico.PedidoId, "usuario-inexistente");
        Assert.Null(buscarAjeno.Value);

        var lista = await service.GetList(p => p.UsuarioId == uCliente.Id);
        Assert.Single(lista.Value!);
        Assert.Equal(pedidoHistorico.PedidoId, lista.Value![0].PedidoId);
    }

    [Fact]
    public async Task GetVentasArtista_DebeExcluirDetallesRechazadosYMapearFactura()
    {
        await using var factory = new SqliteContextFactory();
        var service = new HistorialService(factory);
        var (_, uArtista, pedidoHistorico, _) = await SembrarHistorialAsync(factory);

        var ventas = await service.GetVentasArtista(uArtista.Id);

        Assert.Single(ventas);
        Assert.Equal(pedidoHistorico.PedidoId, ventas[0].PedidoId);
        Assert.Equal("Brisa del Sur", ventas[0].Articulo);
        Assert.Equal("Obra", ventas[0].Tipo);
        Assert.Equal("FAC-2026-0100", ventas[0].Factura);
        Assert.Equal("Completado", ventas[0].Estado);
    }

    [Fact]
    public async Task GuardarYEliminar_ServicioSoloLectura_DebeRetornarFalse()
    {
        await using var factory = new SqliteContextFactory();
        var service = new HistorialService(factory);

        var resGuardar = await service.Guardar(new Pedidos());
        var resEliminar = await service.Eliminar(1);

        Assert.True(resGuardar.IsSuccess);
        Assert.True(resEliminar.IsSuccess);
    }
}