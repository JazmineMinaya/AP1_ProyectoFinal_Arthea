using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class ServiciosServiceTests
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
        var service = new ServiciosService(factory);
        var artista1 = await CrearArtistaAsync(factory);
        var artista2 = await CrearArtistaAsync(factory);

        var servicio = new Servicios
        {
            ArtistaId = artista1.ArtistaId,
            Nombre = "Retrato al Óleo Personalizado",
            Categoria = "Pintura",
            Tecnica = "Óleo",
            Descripcion = "Retrato realista en lienzo a partir de fotografía",
            GuiaRequerimientos = "Adjuntar foto frontal con buena iluminación",
            ModalidadEntrega = "Presencial",
            Precio = 7500m,
            Estado = true,
            Imagen1 = "/imagenes/servicios/portada1.jpg"
        };

        var resInsertar = await service.Guardar(servicio);
        Assert.True(resInsertar.IsSuccess);
        Assert.True(servicio.ServicioId > 0);

        servicio.ArtistaId = artista2.ArtistaId;
        servicio.Nombre = "Ilustración Digital Editorial";
        servicio.Categoria = "Ilustración";
        servicio.Tecnica = "Ilustración digital";
        servicio.Descripcion = "Ilustración en alta resolución 300 DPI";
        servicio.GuiaRequerimientos = "Indicar paleta de colores y dimensiones";
        servicio.ModalidadEntrega = "Digital";
        servicio.Precio = 4500m;
        servicio.Estado = false;
        servicio.Imagen1 = "/imagenes/servicios/portada2.jpg";
        servicio.Imagen2 = "/imagenes/servicios/extra2.jpg";

        var resModificar = await service.Guardar(servicio);
        Assert.True(resModificar.IsSuccess);

        var buscado = await service.Buscar(servicio.ServicioId);
        Assert.NotNull(buscado.Value);
        Assert.Equal(artista2.ArtistaId, buscado.Value!.ArtistaId);
        Assert.Equal("Ilustración Digital Editorial", buscado.Value.Nombre);
        Assert.Equal("Ilustración", buscado.Value.Categoria);
        Assert.Equal("Ilustración digital", buscado.Value.Tecnica);
        Assert.Equal("Digital", buscado.Value.ModalidadEntrega);
        Assert.Equal(4500m, buscado.Value.Precio);
        Assert.False(buscado.Value.Estado);
        Assert.Equal("/imagenes/servicios/portada2.jpg", buscado.Value.Imagen1);
        Assert.Equal("/imagenes/servicios/extra2.jpg", buscado.Value.Imagen2);
        Assert.NotNull(buscado.Value.Artista);
        Assert.NotNull(buscado.Value.Artista!.Usuario);
    }

    [Fact]
    public async Task GetList_ConCriterio_DebeFiltrarPorEstadoYCategoria()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ServiciosService(factory);
        var artista = await CrearArtistaAsync(factory);

        await service.Guardar(new Servicios
        {
            ArtistaId = artista.ArtistaId,
            Nombre = "Restauración de Marcos",
            Categoria = "Artesanía",
            Tecnica = "Tallado",
            Descripcion = "Restauración artesanal en madera",
            GuiaRequerimientos = "Enviar medidas del marco",
            ModalidadEntrega = "Presencial",
            Precio = 3200m,
            Estado = true,
            Imagen1 = "/imagenes/servicios/marco.jpg"
        });

        await service.Guardar(new Servicios
        {
            ArtistaId = artista.ArtistaId,
            Nombre = "Composición Musical",
            Categoria = "Música",
            Tecnica = "Composición",
            Descripcion = "Pieza instrumental original",
            GuiaRequerimientos = "Indicar duración y estilo",
            ModalidadEntrega = "Digital",
            Precio = 6000m,
            Estado = false,
            Imagen1 = "/imagenes/servicios/musica.jpg"
        });

        var lista = await service.GetList(s => s.Estado && s.Categoria == "Artesanía");

        Assert.True(lista.IsSuccess);
        Assert.Single(lista.Value!);
        Assert.Equal("Restauración de Marcos", lista.Value![0].Nombre);
    }

    [Fact]
    public async Task Eliminar_ServicioExistente_DebeEliminarDeBaseDeDatos()
    {
        await using var factory = new SqliteContextFactory();
        var service = new ServiciosService(factory);
        var artista = await CrearArtistaAsync(factory);

        var servicio = new Servicios
        {
            ArtistaId = artista.ArtistaId,
            Nombre = "Sesión Fotográfica Exterior",
            Categoria = "Fotografía",
            Tecnica = "Digital",
            Descripcion = "Cobertura de 2 horas",
            GuiaRequerimientos = "Indicar ubicación y fecha",
            ModalidadEntrega = "Digital",
            Precio = 5500m,
            Estado = true,
            Imagen1 = "/imagenes/servicios/foto.jpg"
        };
        await service.Guardar(servicio);

        var resEliminar = await service.Eliminar(servicio.ServicioId);
        var buscado = await service.Buscar(servicio.ServicioId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(buscado.Value);
    }
}