using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class RegistroServiceTests : IDisposable
{
    private readonly string _tempWebRoot = Path.Combine(Path.GetTempPath(), $"arthea_test_{Guid.NewGuid():N}");

    public RegistroServiceTests()
    {
        Directory.CreateDirectory(_tempWebRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempWebRoot))
            Directory.Delete(_tempWebRoot, recursive: true);
    }

    private sealed class FakeWebHostEnvironment(string webRootPath) : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = webRootPath;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "AP1_ProyectoFinal_Arthea.Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = webRootPath;
        public string EnvironmentName { get; set; } = "Development";
    }

    private static (
        RegistroService Service,
        Contexto ContextoPrincipal,
        UserManager<Usuarios> UserManager
    ) CrearServicio(SqliteContextFactory factory, string webRootPath)
    {
        var contexto = factory.CreateDbContext();

        var userStore = new UserStore<Usuarios, IdentityRole, Contexto, string>(contexto);
        var roleStore = new RoleStore<IdentityRole, Contexto, string>(contexto);
        var normalizer = new UpperInvariantLookupNormalizer();
        var describer = new IdentityErrorDescriber();

        var userManager = new UserManager<Usuarios>(
            userStore,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<Usuarios>(),
            [new UserValidator<Usuarios>()],
            [new PasswordValidator<Usuarios>()],
            normalizer,
            describer,
            null!,
            NullLogger<UserManager<Usuarios>>.Instance);

        var roleManager = new RoleManager<IdentityRole>(
            roleStore,
            [new RoleValidator<IdentityRole>()],
            normalizer,
            describer,
            NullLogger<RoleManager<IdentityRole>>.Instance);

        var env = new FakeWebHostEnvironment(webRootPath);
        var service = new RegistroService(
            factory,
            contexto,
            userManager,
            roleManager,
            env,
            NullLogger<RegistroService>.Instance);

        return (service, contexto, userManager);
    }

    [Fact]
    public async Task RegistrarCliente_DatosValidosConFotoPng_DebeCrearUsuarioRolClienteYArchivo()
    {
        await using var factory = new SqliteContextFactory();
        var (service, contexto, userManager) = CrearServicio(factory, _tempWebRoot);

        byte[] pngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
        var imagenBase64 = $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}";

        var (exito, mensaje) = await service.RegistrarCliente(
            nombres: "Laura",
            apellidos: "Méndez",
            correo: "laura.registro@arthea.com",
            telefono: "8095550101",
            direccion: "Calle El Conde #12",
            password: "Password123*",
            imagenBase64: imagenBase64);

        Assert.True(exito, mensaje);

        var usuario = await userManager.FindByEmailAsync("laura.registro@arthea.com");
        Assert.NotNull(usuario);
        Assert.True(await userManager.IsInRoleAsync(usuario!, "Cliente"));

        var cliente = await contexto.Clientes.FirstOrDefaultAsync(c => c.UsuarioId == usuario!.Id);
        Assert.NotNull(cliente);
        Assert.Equal("Calle El Conde #12", cliente!.Direccion);
        Assert.StartsWith("/imagenes/perfiles/", cliente.FotoPerfil);

        var rutaFisica = Path.Combine(_tempWebRoot, cliente.FotoPerfil!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(rutaFisica));
    }

    [Fact]
    public async Task RegistrarArtista_ValidacionesYCorreoDuplicado_DebeRetornarMensajesDeError()
    {
        await using var factory = new SqliteContextFactory();
        var (service, contexto, userManager) = CrearServicio(factory, _tempWebRoot);

        var sinDisciplina = await service.RegistrarArtista(
            "Elena", "Mora", "elena@arthea.com", "8095550202", "", "Bio", "Password123*", null);
        Assert.False(sinDisciplina.Exito);
        Assert.Contains("disciplina", sinDisciplina.Mensaje);

        var primero = await service.RegistrarArtista(
            "Elena", "Mora", "elena@arthea.com", "8095550202", "Pintura", "Pintora contemporánea", "Password123*", null);
        Assert.True(primero.Exito);

        var usuario = await userManager.FindByEmailAsync("elena@arthea.com");
        Assert.NotNull(usuario);
        Assert.True(await userManager.IsInRoleAsync(usuario!, "Artista"));
        Assert.True(await contexto.Artistas.AnyAsync(a => a.UsuarioId == usuario!.Id && a.Disciplina == "Pintura"));

        var duplicado = await service.RegistrarArtista(
            "Elena", "Mora", "elena@arthea.com", "8095550202", "Escultura", null, "Password123*", null);
        Assert.False(duplicado.Exito);
        Assert.Contains("ya está registrado", duplicado.Mensaje);
    }

    [Fact]
    public async Task CrudIServiceResult_BuscarGetListGuardarYEliminar_DebeGestionarUsuario()
    {
        await using var factory = new SqliteContextFactory();
        var (service, _, userManager) = CrearServicio(factory, _tempWebRoot);

        await service.RegistrarCliente(
            "Carlos", "Santana", "carlos.crud@arthea.com", "8095550303", "Santiago", "Password123*", null);

        var usuario = await userManager.FindByEmailAsync("carlos.crud@arthea.com");
        Assert.NotNull(usuario);

        var buscado = await service.Buscar(usuario!.Id);
        Assert.NotNull(buscado.Value);
        Assert.Equal("Carlos", buscado.Value!.Nombres);

        buscado.Value.Nombres = "Carlos Alberto";
        buscado.Value.Estado = false;
        var resModificar = await service.Guardar(buscado.Value);
        Assert.True(resModificar.IsSuccess);

        var lista = await service.GetList(u => u.Email == "carlos.crud@arthea.com");
        Assert.Single(lista.Value!);
        Assert.Equal("Carlos Alberto", lista.Value![0].Nombres);
        Assert.False(lista.Value[0].Estado);

        
        var resEliminar = await service.Eliminar(usuario.Id);
        var trasEliminar = await service.Buscar(usuario.Id);

        Assert.True(resEliminar.IsSuccess);
        Assert.Null(trasEliminar.Value);
    }
}