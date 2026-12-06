using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class ObrasServiceTests
{
    private static async Task<Artistas> CrearArtistaAsync(SqliteContextFactory factory)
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

        var artista = new Artistas
        {
            UsuarioId = usuario.Id,
            Telefono = "8095550101",
            Disciplina = "Pintura",
            Biografia = "Pintora contemporánea"
        };
        ctx.Artistas.Add(artista);
        await ctx.SaveChangesAsync();
        return artista;
    }

    [Fact]
    public async Task Guardar_InsertarYModificar_DebePersistirCambios()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ObrasService(factory);
        var artista1 = await CrearArtistaAsync(factory);
        var artista2 = await CrearArtistaAsync(factory);

        var obra = new Obras
        {
            ArtistaId = artista1.ArtistaId,
            Titulo = "Atardecer en el Valle",
            Categoria = "Pintura",
            Tecnica = "Óleo",
            Descripcion = "Lienzo 60x80 cm",
            Precio = 15000m,
            Cantidad = 2,
            Estado = "Disponible",
            ImagenUrl = "/imagenes/obras/obra1.jpg"
        };

        var resInsertar = await service.Guardar(obra);
        Assert.True(resInsertar.IsSuccess);
        Assert.True(obra.ObraId > 0);

        obra.ArtistaId = artista2.ArtistaId;
        obra.Titulo = "Atardecer en el Valle (Edición Final)";
        obra.Categoria = "Ilustración";
        obra.Tecnica = "Acrílico";
        obra.Descripcion = "Lienzo restaurado";
        obra.Precio = 18500m;
        obra.Cantidad = 1;
        obra.Estado = "Reservada";
        obra.ImagenUrl = "/imagenes/obras/obra2.jpg";

        var resModificar = await service.Guardar(obra);
        Assert.True(resModificar.IsSuccess);

        var buscada = await service.Buscar(obra.ObraId);
        Assert.NotNull(buscada.Value);
        Assert.Equal(artista2.ArtistaId, buscada.Value!.ArtistaId);
        Assert.Equal("Atardecer en el Valle (Edición Final)", buscada.Value.Titulo);
        Assert.Equal("Ilustración", buscada.Value.Categoria);
        Assert.Equal("Acrílico", buscada.Value.Tecnica);
        Assert.Equal("Lienzo restaurado", buscada.Value.Descripcion);
        Assert.Equal(18500m, buscada.Value.Precio);
        Assert.Equal(1, buscada.Value.Cantidad);
        Assert.Equal("Reservada", buscada.Value.Estado);
        Assert.Equal("/imagenes/obras/obra2.jpg", buscada.Value.ImagenUrl);
        Assert.NotNull(buscada.Value.Artista);
        Assert.NotNull(buscada.Value.Artista!.Usuario);
    }

    [Fact]
    public async Task GetList_ConCriterio_DebeFiltrarCorrectamente()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ObrasService(factory);
        var artista = await CrearArtistaAsync(factory);

        await service.Guardar(new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Retrato Clásico",
            Categoria = "Ilustración",
            Tecnica = "Carboncillo",
            Descripcion = "Papel algodón",
            Precio = 8000m,
            Cantidad = 1,
            Estado = "Disponible"
        });

        await service.Guardar(new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Brisa Marina",
            Categoria = "Pintura",
            Tecnica = "Acuarela",
            Descripcion = "Vista al mar",
            Precio = 9500m,
            Cantidad = 1,
            Estado = "Vendida"
        });

        var lista = await service.GetList(o => o.Estado == "Disponible");

        Assert.True(lista.IsSuccess);
        Assert.Single(lista.Value!);
        Assert.Equal("Retrato Clásico", lista.Value![0].Titulo);
    }

    [Fact]
    public async Task Eliminar_ObraExistente_DebeEliminarDeBaseDeDatos()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ObrasService(factory);
        var artista = await CrearArtistaAsync(factory);

        var obra = new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Escultura de Bronce",
            Categoria = "Escultura",
            Tecnica = "Fundición",
            Descripcion = "Pieza única",
            Precio = 22000m,
            Cantidad = 1,
            Estado = "Disponible"
        };
        await service.Guardar(obra);

        var resEliminar = await service.Eliminar(obra.ObraId);
        var buscada = await service.Buscar(obra.ObraId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(buscada.Value);
    }
}