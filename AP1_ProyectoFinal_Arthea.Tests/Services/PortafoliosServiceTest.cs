using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class PortafoliosServiceTests
{
    private static async Task<(Artistas Artista, Obras Obra1, Obras Obra2, Obras Obra3)> SembrarArtistaYObrasAsync(SqliteContextFactory factory)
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

        var obra1 = new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Luz de Mañana",
            Categoria = "Pintura",
            Tecnica = "Óleo",
            Descripcion = "Obra 1",
            Precio = 10000m,
            Cantidad = 1,
            Estado = "Disponible"
        };
        var obra2 = new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Sombra Nocturna",
            Categoria = "Pintura",
            Tecnica = "Acrílico",
            Descripcion = "Obra 2",
            Precio = 12000m,
            Cantidad = 1,
            Estado = "Disponible"
        };
        var obra3 = new Obras
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Horizonte Caribeño",
            Categoria = "Ilustración",
            Tecnica = "Acuarela",
            Descripcion = "Obra 3",
            Precio = 8500m,
            Cantidad = 1,
            Estado = "Disponible"
        };

        ctx.Obras.AddRange(obra1, obra2, obra3);
        await ctx.SaveChangesAsync();

        return (artista, obra1, obra2, obra3);
    }

    [Fact]
    public async Task Guardar_InsertarYModificarMasterDetail_DebePersistirYReemplazarDetalles()
    {
        await using var factory = new SqliteContextFactory();
        var service = new PortafoliosService(factory);
        var (artista, obra1, obra2, obra3) = await SembrarArtistaYObrasAsync(factory);

        var portafolio = new Portafolios
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Colección Primavera 2026",
            Descripcion = "Selección de óleos y acrílicos",
            ImagenPortada = "/imagenes/portafolios/portada1.jpg",
            PortafoliosDetalle =
            [
                new PortafoliosDetalle { ObraId = obra1.ObraId },
                new PortafoliosDetalle { ObraId = obra2.ObraId }
            ]
        };

        var resInsertar = await service.Guardar(portafolio);
        Assert.True(resInsertar.IsSuccess);
        Assert.True(portafolio.PortafolioId > 0);

        var insertado = await service.Buscar(portafolio.PortafolioId);
        Assert.NotNull(insertado.Value);
        Assert.Equal(2, insertado.Value!.PortafoliosDetalle.Count);
        Assert.NotNull(insertado.Value.Artista);
        Assert.NotNull(insertado.Value.Artista!.Usuario);

        portafolio.Titulo = "Colección Primavera (Edición Curada)";
        portafolio.Descripcion = "Descripción actualizada";
        portafolio.ImagenPortada = "/imagenes/portafolios/portada2.jpg";
        portafolio.PortafoliosDetalle =
        [
            new PortafoliosDetalle { ObraId = obra3.ObraId }
        ];

        var resModificar = await service.Guardar(portafolio);
        Assert.True(resModificar.IsSuccess);

        var modificado = await service.Buscar(portafolio.PortafolioId);
        Assert.NotNull(modificado.Value);
        Assert.Equal("Colección Primavera (Edición Curada)", modificado.Value!.Titulo);
        Assert.Equal("Descripción actualizada", modificado.Value.Descripcion);
        Assert.Equal("/imagenes/portafolios/portada2.jpg", modificado.Value.ImagenPortada);
        Assert.Single(modificado.Value.PortafoliosDetalle);
        Assert.Equal(obra3.ObraId, modificado.Value.PortafoliosDetalle.First().ObraId);
        Assert.Equal("Horizonte Caribeño", modificado.Value.PortafoliosDetalle.First().Obra!.Titulo);
    }

    [Fact]
    public async Task GetList_ConCriterio_DebeFiltrarYTraerObrasIncluidas()
    {
        await using var factory = new SqliteContextFactory();
        var service = new PortafoliosService(factory);
        var (artista, obra1, obra2, _) = await SembrarArtistaYObrasAsync(factory);

        await service.Guardar(new Portafolios
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Serie Azul",
            Descripcion = "Obras en tonos fríos",
            ImagenPortada = "/imagenes/portafolios/azul.jpg",
            PortafoliosDetalle = [new PortafoliosDetalle { ObraId = obra1.ObraId }]
        });

        await service.Guardar(new Portafolios
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Serie Tierra",
            Descripcion = "Obras en tonos cálidos",
            ImagenPortada = "/imagenes/portafolios/tierra.jpg",
            PortafoliosDetalle = [new PortafoliosDetalle { ObraId = obra2.ObraId }]
        });

        var lista = await service.GetList(p => p.Titulo.Contains("Azul"));

        Assert.True(lista.IsSuccess);
        Assert.Single(lista.Value!);
        Assert.Single(lista.Value![0].PortafoliosDetalle);
    }

    [Fact]
    public async Task Eliminar_PortafolioConDetalles_DebeBorrarCabeceraYDetalles()
    {
        await using var factory = new SqliteContextFactory();
        var service = new PortafoliosService(factory);
        var (artista, obra1, obra2, _) = await SembrarArtistaYObrasAsync(factory);

        var portafolio = new Portafolios
        {
            ArtistaId = artista.ArtistaId,
            Titulo = "Portafolio Temporal",
            Descripcion = "Para prueba de borrado",
            ImagenPortada = "/imagenes/portafolios/temp.jpg",
            PortafoliosDetalle =
            [
                new PortafoliosDetalle { ObraId = obra1.ObraId },
                new PortafoliosDetalle { ObraId = obra2.ObraId }
            ]
        };
        await service.Guardar(portafolio);

        var resEliminar = await service.Eliminar(portafolio.PortafolioId);
        var buscado = await service.Buscar(portafolio.PortafolioId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(buscado.Value);

        await using var ctxCheck = await factory.CreateDbContextAsync();
        var detallesRestantes = await ctxCheck.PortafoliosDetalle
            .CountAsync(d => d.PortafolioId == portafolio.PortafolioId);
        Assert.Equal(0, detallesRestantes);
    }
}