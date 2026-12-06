using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class ArtistasServiceTests
{
    private static async Task<Usuarios> CrearUsuarioAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();
        var usuario = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"artista_{Guid.NewGuid():N}@arthea.com",
            Email = $"artista_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Elena",
            Apellidos = "Mora"
        };
        ctx.Users.Add(usuario);
        await ctx.SaveChangesAsync();
        return usuario;
    }

    [Fact]
    public async Task Guardar_InsertarYModificar_DebePersistirCambios()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ArtistasService(factory);
        var usuario = await CrearUsuarioAsync(factory);

        var artista = new Artistas
        {
            UsuarioId = usuario.Id,
            Telefono = "8095550101",
            Disciplina = "Óleo",
            Biografia = "Pintora contemporánea",
            FotoPerfil = "/imagenes/artistas/elena1.png"
        };

        var resInsertar = await service.Guardar(artista);
        Assert.True(resInsertar.IsSuccess);
        Assert.True(artista.ArtistaId > 0);

        artista.Telefono = "8095559999";
        artista.Disciplina = "Escultura";
        artista.Biografia = "Escultora y pintora";
        artista.FotoPerfil = "/imagenes/artistas/elena2.png";

        var resModificar = await service.Guardar(artista);
        Assert.True(resModificar.IsSuccess);

        var buscado = await service.Buscar(artista.ArtistaId);
        Assert.NotNull(buscado.Value);
        Assert.Equal("8095559999", buscado.Value!.Telefono);
        Assert.Equal("Escultura", buscado.Value.Disciplina);
        Assert.Equal("Escultora y pintora", buscado.Value.Biografia);
        Assert.Equal("/imagenes/artistas/elena2.png", buscado.Value.FotoPerfil);
        Assert.NotNull(buscado.Value.Usuario);
    }

    [Fact]
    public async Task GetList_ConCriterio_DebeFiltrarCorrectamente()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ArtistasService(factory);
        var u1 = await CrearUsuarioAsync(factory);
        var u2 = await CrearUsuarioAsync(factory);

        await service.Guardar(new Artistas { UsuarioId = u1.Id, Telefono = "8091111111", Disciplina = "Pintura" });
        await service.Guardar(new Artistas { UsuarioId = u2.Id, Telefono = "8092222222", Disciplina = "Fotografía" });

        var lista = await service.GetList(a => a.Disciplina == "Pintura");

        Assert.True(lista.IsSuccess);
        Assert.Single(lista.Value!);
        Assert.Equal(u1.Id, lista.Value![0].UsuarioId);
    }

    [Fact]
    public async Task Eliminar_ArtistaExistente_DebeEliminarDeBaseDeDatos()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ArtistasService(factory);
        var usuario = await CrearUsuarioAsync(factory);

        var artista = new Artistas
        {
            UsuarioId = usuario.Id,
            Telefono = "8093333333",
            Disciplina = "Grabado"
        };
        await service.Guardar(artista);

        var resEliminar = await service.Eliminar(artista.ArtistaId);
        var buscado = await service.Buscar(artista.ArtistaId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(buscado.Value);
    }
}