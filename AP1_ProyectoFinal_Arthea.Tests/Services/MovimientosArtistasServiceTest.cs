using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class MovimientosArtistasServiceTest
{
    [Fact]
    public async Task Guardar_NoDebeRegistrarMovimientoManualmente()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest("Administrador"));

        var movimiento = new MovimientosArtistas
        {
            ArtistaId = 1,
            ReembolsoDetalleId = 1,
            Fecha = DateTime.Now,
            Tipo = "Cargo",
            Concepto = "Cargo por reembolso",
            Monto = 450m
        };

        await service.Guardar(movimiento);

        await using var contexto = factory.CreateDbContext();

        Assert.Empty(await contexto.MovimientosArtistas.ToListAsync());
    }

    [Fact]
    public async Task Eliminar_MovimientoInexistente_NoDebeGenerarError()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest("Administrador"));

        var resultado = await service.Eliminar(999);

        Assert.NotNull(resultado);

        await using var contexto = factory.CreateDbContext();

        Assert.Empty(await contexto.MovimientosArtistas.ToListAsync());
    }

    [Fact]
    public async Task Buscar_MovimientoInexistente_DebeRetornarNulo()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest("Administrador"));

        var resultado = await service.Buscar(999);

        Assert.Null(resultado.Value);
    }

    [Theory]
    [InlineData("Administrador")]
    [InlineData("Artista")]
    [InlineData("Cliente")]
    public async Task GetList_SinMovimientos_DebeRetornarListaVacia(string rol)
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest(rol));

        var resultado = await service.GetList(m => true);

        Assert.Empty(resultado.Value!);
    }

    [Fact]
    public async Task GetList_FiltrarPorFechaYTipo_DebeRetornarListaVacia()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest("Administrador"));

        var desde = DateTime.Today.AddDays(-7);
        var hasta = DateTime.Today.AddDays(1);

        var resultado = await service.GetList(m => m.Tipo == "Cargo" && m.Fecha >= desde && m.Fecha < hasta);

        Assert.Empty(resultado.Value!);
    }

    [Theory]
    [InlineData("Administrador")]
    [InlineData("Artista")]
    [InlineData("Cliente")]
    public async Task GetTotalCargos_SinMovimientos_DebeRetornarCero(string rol)
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest(rol));

        var total = await service.GetTotalCargos(1);

        Assert.Equal(0m, total);
    }

    [Fact]
    public async Task GetList_UsuarioNoAutenticado_DebeRetornarListaVacia()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest());

        var resultado = await service.GetList(m => true);

        Assert.Empty(resultado.Value!);
    }

    [Fact]
    public async Task GetTotalCargos_UsuarioNoAutenticado_DebeRetornarCero()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest());

        var total = await service.GetTotalCargos(1);

        Assert.Equal(0m, total);
    }

    [Fact]
    public async Task Buscar_UsuarioNoAutenticado_DebeRetornarNulo()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new MovimientosArtistasService(factory, new AutenticacionReembolsosTest());

        var resultado = await service.Buscar(1);

        Assert.Null(resultado.Value);
    }
}

internal sealed class FabricaContextoReembolsosTest : IDbContextFactory<Contexto>, IDisposable
{
    private readonly SqliteConnection conexion;
    private readonly DbContextOptions<Contexto> opciones;

    public FabricaContextoReembolsosTest()
    {
        conexion = new SqliteConnection("Data Source=:memory:");
        conexion.Open();

        opciones = new DbContextOptionsBuilder<Contexto>()
            .UseSqlite(conexion)
            .Options;

        using var contexto = CreateDbContext();

        contexto.Database.EnsureCreated();
    }

    public Contexto CreateDbContext()
    {
        return new Contexto(opciones);
    }

    public void Dispose()
    {
        conexion.Dispose();
    }
}

internal sealed class AutenticacionReembolsosTest : AuthenticationStateProvider
{
    private AuthenticationState autenticacion;

    public AutenticacionReembolsosTest(string? rol = null, string usuarioId = "usuario-prueba")
    {
        autenticacion = CrearAutenticacion(rol, usuarioId);
    }

    private AuthenticationState CrearAutenticacion(string? rol, string usuarioId)
    {
        if (string.IsNullOrWhiteSpace(rol))
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuarioId),
            new(ClaimTypes.Name, "Usuario de prueba"),
            new(ClaimTypes.Role, rol)
        };

        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")));
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return Task.FromResult(autenticacion);
    }

    public void CambiarUsuario(string? rol, string usuarioId = "usuario-prueba")
    {
        autenticacion = CrearAutenticacion(rol, usuarioId);

        NotifyAuthenticationStateChanged(Task.FromResult(autenticacion));
    }
}
