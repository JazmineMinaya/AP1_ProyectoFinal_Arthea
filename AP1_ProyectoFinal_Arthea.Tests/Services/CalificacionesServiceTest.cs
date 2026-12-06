using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class CalificacionesServiceTests
{
    private sealed class FakeAuthenticationStateProvider : AuthenticationStateProvider
    {
        private AuthenticationState estado = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            return Task.FromResult(estado);
        }

        public void Autenticar(string usuarioId, string rol = "Cliente")
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, usuarioId),
                new Claim(ClaimTypes.Role, rol)
            };

            var identidad = new ClaimsIdentity(claims, "Test");
            estado = new AuthenticationState(new ClaimsPrincipal(identidad));

            NotifyAuthenticationStateChanged(Task.FromResult(estado));
        }
    }

    private static async Task<(Clientes Cliente1, Clientes Cliente2, Artistas Artista, Obras Obra)> SembrarDatosBaseAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();

        var uCliente1 = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cli1_{Guid.NewGuid():N}@arthea.com",
            Email = $"cli1_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Ana",
            Apellidos = "Gómez",
            Estado = true
        };

        var uCliente2 = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"cli2_{Guid.NewGuid():N}@arthea.com",
            Email = $"cli2_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Luis",
            Apellidos = "Pérez",
            Estado = true
        };

        var uArtista = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"art_{Guid.NewGuid():N}@arthea.com",
            Email = $"art_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Carlos",
            Apellidos = "Ruiz",
            Estado = true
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

        var (cliente1, _, artista, obra) = await SembrarDatosBaseAsync(factory);

        var authenticationStateProvider = new FakeAuthenticationStateProvider();
        authenticationStateProvider.Autenticar(cliente1.UsuarioId);

        using var service = new CalificacionesService(factory, authenticationStateProvider);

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

        var guardada = await service.ObtenerMiCalificacion(obraId: obra.ObraId);

        Assert.NotNull(guardada);
        Assert.Equal(3, guardada!.Puntuacion);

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
        Assert.Equal(guardada.CalificacionId, lista.Value![0].CalificacionId);
        Assert.Equal(5, lista.Value[0].Puntuacion);
        Assert.Equal("Excelente obra", lista.Value[0].Comentario);
    }

    [Fact]
    public async Task ObtenerPromedios_DebeCalcularPromedioYTotalCorrectamente()
    {
        await using var factory = new SqliteContextFactory();

        var (cliente1, cliente2, artista, obra) = await SembrarDatosBaseAsync(factory);

        var authenticationStateProvider = new FakeAuthenticationStateProvider();

        using var service = new CalificacionesService(factory, authenticationStateProvider);

        authenticationStateProvider.Autenticar(cliente1.UsuarioId);

        var primera = await service.Guardar(new Calificaciones
        {
            ClienteId = cliente1.ClienteId,
            ArtistaId = artista.ArtistaId,
            ObraId = obra.ObraId,
            Puntuacion = 4
        });

        Assert.True(primera.IsSuccess);

        var calificacionCliente1 = await service.ObtenerMiCalificacion(obraId: obra.ObraId);

        Assert.NotNull(calificacionCliente1);
        Assert.Equal(4, calificacionCliente1!.Puntuacion);

        authenticationStateProvider.Autenticar(cliente2.UsuarioId);

        var segunda = await service.Guardar(new Calificaciones
        {
            ClienteId = cliente2.ClienteId,
            ArtistaId = artista.ArtistaId,
            ObraId = obra.ObraId,
            Puntuacion = 5
        });

        Assert.True(segunda.IsSuccess);

        var calificacionCliente2 = await service.ObtenerMiCalificacion(obraId: obra.ObraId);

        Assert.NotNull(calificacionCliente2);
        Assert.Equal(5, calificacionCliente2!.Puntuacion);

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

        var (cliente1, _, artista, obra) = await SembrarDatosBaseAsync(factory);

        var authenticationStateProvider = new FakeAuthenticationStateProvider();
        authenticationStateProvider.Autenticar(cliente1.UsuarioId);

        using var service = new CalificacionesService(factory, authenticationStateProvider);

        var calificacion = new Calificaciones
        {
            ClienteId = cliente1.ClienteId,
            ArtistaId = artista.ArtistaId,
            ObraId = obra.ObraId,
            Puntuacion = 4,
            Comentario = "Muy buena obra"
        };

        var resGuardar = await service.Guardar(calificacion);

        Assert.True(resGuardar.IsSuccess);

        var guardada = await service.ObtenerMiCalificacion(obraId: obra.ObraId);

        Assert.NotNull(guardada);

        var buscada = await service.Buscar(guardada!.CalificacionId);

        Assert.NotNull(buscada.Value);
        Assert.NotNull(buscada.Value!.Cliente);
        Assert.NotNull(buscada.Value.Artista);

        var resEliminar = await service.Eliminar(guardada.CalificacionId);
        var trasEliminar = await service.Buscar(guardada.CalificacionId);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(trasEliminar.Value);
    }
}
