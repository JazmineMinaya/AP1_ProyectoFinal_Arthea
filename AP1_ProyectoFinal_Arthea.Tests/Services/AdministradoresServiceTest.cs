using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class AdministradoresServiceTests
{
    private static async Task<Usuarios> CrearUsuarioAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();
        var usuario = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"admin_{Guid.NewGuid():N}@arthea.com",
            Email = $"admin_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Carlos",
            Apellidos = "Santana"
        };
        ctx.Users.Add(usuario);
        await ctx.SaveChangesAsync();
        return usuario;
    }

    [Fact]
    public async Task Guardar_InsertarYModificar_DebePersistirCambios()
    {
        await using var factory = new SqliteContextFactory();
        var service = new AdministradoresService(factory);
        var usuario = await CrearUsuarioAsync(factory);

        var admin = new Administradores
        {
            UsuarioId = usuario.Id,
            FotoPerfil = "/imagenes/admins/foto1.png"
        };

        var resInsertar = await service.Guardar(admin);
        Assert.True(resInsertar.IsSuccess);
        Assert.True(admin.AdministradorId > 0);

        admin.FotoPerfil = "/imagenes/admins/foto2.png";
        var resModificar = await service.Guardar(admin);
        Assert.True(resModificar.IsSuccess);

        var buscado = await service.Buscar(admin.AdministradorId);
        Assert.NotNull(buscado.Value);
        Assert.Equal("/imagenes/admins/foto2.png", buscado.Value!.FotoPerfil);
        Assert.NotNull(buscado.Value.Usuario);
    }

    [Fact]
    public async Task GetList_ConCriterio_DebeFiltrarCorrectamente()
    {
        await using var factory = new SqliteContextFactory();
        var service = new AdministradoresService(factory);
        var u1 = await CrearUsuarioAsync(factory);
        var u2 = await CrearUsuarioAsync(factory);

        await service.Guardar(new Administradores { UsuarioId = u1.Id, FotoPerfil = "foto_a.png" });
        await service.Guardar(new Administradores { UsuarioId = u2.Id, FotoPerfil = "foto_b.png" });

        var lista = await service.GetList(a => a.FotoPerfil == "foto_a.png");

        Assert.True(lista.IsSuccess);
        Assert.Single(lista.Value!);
        Assert.Equal(u1.Id, lista.Value![0].UsuarioId);
    }

    [Fact]
    public async Task Eliminar_AdministradorExistente_DebeEliminarDeBaseDeDatos()
    {
        await using var factory = new SqliteContextFactory();
        var service = new AdministradoresService(factory);
        var usuario = await CrearUsuarioAsync(factory);

        var admin = new Administradores
        {
            UsuarioId = usuario.Id,
            FotoPerfil = "foto_eliminar.png"
        };
        await service.Guardar(admin);

        var resEliminar = await service.Eliminar(admin.AdministradorId);
        var buscado = await service.Buscar(admin.AdministradorId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(buscado.Value);
    }
}