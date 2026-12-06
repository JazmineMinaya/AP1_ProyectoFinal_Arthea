using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class CalificacionesServiceTests
{
    private static async Task<(Clientes Cliente1, Clientes Cliente2, Artistas Artista, Obras Obra)> SembrarDatosBaseAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();

        var uCliente1 = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cli1_{Guid.NewGuid():N}@arthea.com",
            Email = $"cli1_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Ana",
            Apellidos = "Gómez"
        };
        var uCliente2 = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cli2_{Guid.NewGuid():N}@arthea.com",
            Email = $"cli2_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Luis",
            Apellidos = "Pérez"
        };
        var uArtista = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"art_{Guid.NewGuid():N}@arthea.com",
            Email = $"art_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Carlos",
            Apellidos = "Ruiz"
        };
        ctx.Users.AddRange(uCliente1, uCliente2, uArtista);

        var cliente1 = new Clientes { UsuarioId = uCliente1.Id, Telefono = "8090001111", Direccion = "Santo Domingo" };
        var cliente2 = new Clientes { UsuarioId = uCliente2.Id, Telefono = "8090003333", Direccion = "Santiago" };
        var artista = new Artistas { UsuarioId = uArtista.Id, Telefono = "8090002222", Disciplina = "Pintura", Biografia = "Bio" };
        ctx.Clientes.AddRange(cliente1, cliente2);
        ctx.Artistas.Add(artista);
        await ctx.SaveChangesAsync();

        var obra = new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Paisaje Dorado",
            Categoria = "Pintura",
            Tecnica = "Óleo",
            Descripcion = "Lienzo original",
            Precio = 12000m,
            Cantidad = 1,
            Estado = "Disponible"
        };
        ctx.Obras.Add(obra);
        await ctx.SaveChangesAsync();

        return (cliente1, cliente2, artista, obra);
    }

    [Fact]
    public async Task Guardar_MismoClienteYObra_DebeActualizarSinDuplicar()
    {
        await using var factory = new SqliteContextFactory();
        var service = new CalificacionesService(factory);
        var (cliente1, _, artista, obra) = await SembrarDatosBaseAsync(factory);

        var primera = new Calificaciones
        {
            ClienteId = cliente1.ClienteId,
            ArtistaId = artista.ArtistaId,
            ObraId = obra.ObraId,
            Puntuacion = 3,
            Comentario = "Buena obra"
        };
        var resInsertar = await service.Guardar(primera);
        Assert.True(resInsertar.IsSuccess);

        var segunda = new Calificaciones
        {
            ClienteId = cliente1.ClienteId,
            ArtistaId = artista.ArtistaId,
            ObraId = obra.ObraId,
            Puntuacion = 5,
            Comentario = "Excelente obra"
        };
        var resActualizar = await service.Guardar(segunda);
        Assert.True(resActualizar.IsSuccess);

        var lista = await service.GetList(c => c.ObraId == obra.ObraId);
        Assert.Single(lista.Value!);
        Assert.Equal(5, lista.Value![0].Puntuacion);
        Assert.Equal("Excelente obra", lista.Value[0].Comentario);
    }

    [Fact]
    public async Task ObtenerPromedios_DebeCalcularPromedioYTotalCorrectamente()
    {
        await using var factory = new SqliteContextFactory();
        var service = new CalificacionesService(factory);
        var (cliente1, cliente2, artista, obra) = await SembrarDatosBaseAsync(factory);

        await service.Guardar(new Calificaciones
        {
            ClienteId = cliente1.ClienteId,
            ArtistaId = artista.ArtistaId,
            ObraId = obra.ObraId,
            Puntuacion = 4
        });
        await service.Guardar(new Calificaciones
        {
            ClienteId = cliente2.ClienteId,
            ArtistaId = artista.ArtistaId,
            ObraId = obra.ObraId,
            Puntuacion = 5
        });

        var promediosObras = await service.ObtenerPromediosObras();
        var promediosArtistas = await service.ObtenerPromediosArtistas();

        Assert.True(promediosObras.ContainsKey(obra.ObraId));
        Assert.Equal(4.5, promediosObras[obra.ObraId].Promedio);
        Assert.Equal(2, promediosObras[obra.ObraId].Total);

        Assert.True(promediosArtistas.ContainsKey(artista.ArtistaId));
        Assert.Equal(4.5, promediosArtistas[artista.ArtistaId].Promedio);
        Assert.Equal(2, promediosArtistas[artista.ArtistaId].Total);
    }

    [Fact]
    public async Task BuscarYEliminar_CalificacionExistente_DebeFuncionar()
    {
        await using var factory = new SqliteContextFactory();
        var service = new CalificacionesService(factory);
        var (cliente1, _, artista, _) = await SembrarDatosBaseAsync(factory);

        var calificacion = new Calificaciones
        {
            ClienteId = cliente1.ClienteId,
            ArtistaId = artista.ArtistaId,
            Puntuacion = 4,
            Comentario = "Muy buen trato"
        };
        await service.Guardar(calificacion);

        var buscada = await service.Buscar(calificacion.CalificacionId);
        Assert.NotNull(buscada.Value);
        Assert.NotNull(buscada.Value!.Cliente);
        Assert.NotNull(buscada.Value.Artista);

        var resEliminar = await service.Eliminar(calificacion.CalificacionId);
        var trasEliminar = await service.Buscar(calificacion.CalificacionId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(trasEliminar.Value);
    }
}