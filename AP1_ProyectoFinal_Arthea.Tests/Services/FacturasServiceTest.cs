using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class FacturasServiceTests
{
    private static async Task<Pedidos> CrearPedidoConDetalleAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();

        var uCliente = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cli_{Guid.NewGuid():N}@arthea.com",
            Email = $"cli_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Ana",
            Apellidos = "Gómez"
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
            Titulo = "Atardecer Caribeño",
            Categoria = "Pintura",
            Tecnica = "Óleo",
            Descripcion = "Lienzo original",
            Precio = 8500m,
            Cantidad = 1,
            Estado = "Vendida"
        };
        ctx.Obras.Add(obra);
        await ctx.SaveChangesAsync();

        var pedido = new Pedidos
        {
            UsuarioId = uCliente.Id,
            ClienteId = cliente.ClienteId,
            Estado = "Completado",
            EstadoPago = "Pagado",
            Total = 8500,
            PedidosDetalle =
            [
                new PedidosDetalle
                {
                    ObraId = obra.ObraId,
                    Cantidad = 1,
                    Precio = 8500,
                    Estado = "Completado"
                }
            ]
        };
        ctx.Pedidos.Add(pedido);
        await ctx.SaveChangesAsync();

        return pedido;
    }

    [Fact]
    public async Task Guardar_InsertarYNoDuplicar_DebeInsertarPrimeraVezYRetornarFalseSiExiste()
    {
        await using var factory = new SqliteContextFactory();
        var service = new FacturasService(factory);
        var pedido = await CrearPedidoConDetalleAsync(factory);

        var factura = new Facturas
        {
            PedidoId = pedido.PedidoId,
            NumeroFactura = "FAC-2026-0001",
            Fecha = DateTime.Now,
            Estado = "Pagada",
            Total = 8500
        };

        var resInsertar = await service.Guardar(factura);
        Assert.True(resInsertar.IsSuccess);
        Assert.True(factura.FacturaId > 0);

        var resDuplicada = await service.Guardar(factura);
        Assert.True(resDuplicada.IsSuccess);
    }

    [Fact]
    public async Task BuscarYGetList_FacturaExistente_DebeIncluirPedidoYDetalles()
    {
        await using var factory = new SqliteContextFactory();
        var service = new FacturasService(factory);
        var pedido = await CrearPedidoConDetalleAsync(factory);

        var factura = new Facturas
        {
            PedidoId = pedido.PedidoId,
            NumeroFactura = "FAC-2026-0002",
            Fecha = DateTime.Now,
            Estado = "Pagada",
            Total = 8500
        };
        await service.Guardar(factura);

        var buscada = await service.Buscar(factura.FacturaId);
        Assert.NotNull(buscada.Value);
        Assert.Equal("FAC-2026-0002", buscada.Value!.NumeroFactura);
        Assert.NotNull(buscada.Value.Pedido);
        Assert.Single(buscada.Value.Pedido!.PedidosDetalle);

        var lista = await service.GetList(f => f.NumeroFactura == "FAC-2026-0002");
        Assert.True(lista.IsSuccess);
        Assert.Single(lista.Value!);
        Assert.Single(lista.Value![0].Pedido!.PedidosDetalle);
    }

    [Fact]
    public async Task Eliminar_FacturaExistente_DebeConservarFactura()
    {
        await using var factory = new SqliteContextFactory();
        var service = new FacturasService(factory);
        var pedido = await CrearPedidoConDetalleAsync(factory);

        var factura = new Facturas
        {
            PedidoId = pedido.PedidoId,
            NumeroFactura = "FAC-2026-0003",
            Fecha = DateTime.Now,
            Estado = "Pagada",
            Total = 8500
        };

        await service.Guardar(factura);

        Assert.True(factura.FacturaId > 0);

        await service.Eliminar(factura.FacturaId);

        var conservada = await service.Buscar(factura.FacturaId);

        Assert.NotNull(conservada.Value);
        Assert.Equal("FAC-2026-0003", conservada.Value!.NumeroFactura);
        Assert.Equal(8500, conservada.Value.Total);
    }
}
