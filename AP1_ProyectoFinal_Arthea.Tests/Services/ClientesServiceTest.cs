using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class ClientesServiceTests
{
    private static async Task<Usuarios> CrearUsuarioAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();
        var usuario = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cliente_{Guid.NewGuid():N}@arthea.com",
            Email = $"cliente_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Laura",
            Apellidos = "Méndez"
        };
        ctx.Users.Add(usuario);
        await ctx.SaveChangesAsync();
        return usuario;
    }

    [Fact]
    public async Task Guardar_InsertarYModificar_DebePersistirCambios()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ClientesService(factory);
        var usuario = await CrearUsuarioAsync(factory);

        var cliente = new Clientes
        {
            UsuarioId = usuario.Id,
            Telefono = "8095550101",
            Direccion = "Calle El Conde #12",
            FotoPerfil = "/imagenes/clientes/laura1.png"
        };

        var resInsertar = await service.Guardar(cliente);
        Assert.True(resInsertar.IsSuccess);
        Assert.True(cliente.ClienteId > 0);

        cliente.Telefono = "8095559999";
        cliente.Direccion = "Av. Winston Churchill #45";
        cliente.FotoPerfil = "/imagenes/clientes/laura2.png";

        var resModificar = await service.Guardar(cliente);
        Assert.True(resModificar.IsSuccess);

        var buscado = await service.Buscar(cliente.ClienteId);
        Assert.NotNull(buscado.Value);
        Assert.Equal("8095559999", buscado.Value!.Telefono);
        Assert.Equal("Av. Winston Churchill #45", buscado.Value.Direccion);
        Assert.Equal("/imagenes/clientes/laura2.png", buscado.Value.FotoPerfil);
        Assert.NotNull(buscado.Value.Usuario);
    }

    [Fact]
    public async Task GetList_ConCriterio_DebeFiltrarCorrectamente()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ClientesService(factory);
        var u1 = await CrearUsuarioAsync(factory);
        var u2 = await CrearUsuarioAsync(factory);

        await service.Guardar(new Clientes { UsuarioId = u1.Id, Telefono = "8091111111", Direccion = "Santiago" });
        await service.Guardar(new Clientes { UsuarioId = u2.Id, Telefono = "8092222222", Direccion = "Santo Domingo" });

        var lista = await service.GetList(c => c.Direccion == "Santiago");

        Assert.True(lista.IsSuccess);
        Assert.Single(lista.Value!);
        Assert.Equal(u1.Id, lista.Value![0].UsuarioId);
    }

    [Fact]
    public async Task Eliminar_ClienteExistente_DebeEliminarDeBaseDeDatos()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ClientesService(factory);
        var usuario = await CrearUsuarioAsync(factory);

        var cliente = new Clientes
        {
            UsuarioId = usuario.Id,
            Telefono = "8093333333",
            Direccion = "San Francisco de Macorís"
        };
        await service.Guardar(cliente);

        var resEliminar = await service.Eliminar(cliente.ClienteId);
        var buscado = await service.Buscar(cliente.ClienteId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(buscado.Value);
    }
}