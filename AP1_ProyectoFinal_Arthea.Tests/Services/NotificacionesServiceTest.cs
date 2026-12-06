using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Tests.Helpers;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class NotificacionesServiceTests
{
    private sealed class FakeNotificacionesTiempoReal(bool lanzarExcepcion = false) : INotificacionesTiempoReal
    {
        public List<string> UsuariosNotificados { get; } = [];

        public Task Enviar(string usuarioId)
        {
            if (lanzarExcepcion)
                throw new InvalidOperationException("Error simulado de SignalR");

            UsuariosNotificados.Add(usuarioId);
            return Task.CompletedTask;
        }
    }

    private static async Task<Usuarios> CrearUsuarioAsync(SqliteContextFactory factory)
    {
        await using var ctx = await factory.CreateDbContextAsync();
        var usuario = new Usuarios
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"user_{Guid.NewGuid():N}@arthea.com",
            Email = $"user_{Guid.NewGuid():N}@arthea.com",
            Nombres = "Sofía",
            Apellidos = "Castro"
        };
        ctx.Users.Add(usuario);
        await ctx.SaveChangesAsync();
        return usuario;
    }

    [Fact]
    public async Task Enviar_UsuarioValido_DebeGuardarNotificacionYNotificarTiempoReal()
    {
        await using var factory = new SqliteContextFactory();
        var tiempoReal = new FakeNotificacionesTiempoReal();
        var service = new NotificacionesService(factory, tiempoReal);
        var usuario = await CrearUsuarioAsync(factory);

        await service.Enviar(usuario.Id, "Pedido confirmado", "Tu pedido #10 fue recibido.", pedidoId: null);

        var lista = await service.GetList(usuario.Id);
        Assert.Single(lista);
        Assert.Equal("Pedido confirmado", lista[0].Titulo);
        Assert.Equal("Tu pedido #10 fue recibido.", lista[0].Mensaje);
        Assert.False(lista[0].Leida);
        Assert.Single(tiempoReal.UsuariosNotificados);
        Assert.Equal(usuario.Id, tiempoReal.UsuariosNotificados[0]);
    }

    [Fact]
    public async Task Enviar_UsuarioVacioOErrorTiempoReal_DebeManejarSinLanzarExcepcion()
    {
        await using var factory = new SqliteContextFactory();
        var tiempoRealConFallo = new FakeNotificacionesTiempoReal(lanzarExcepcion: true);
        var service = new NotificacionesService(factory, tiempoRealConFallo);
        var usuario = await CrearUsuarioAsync(factory);

        await service.Enviar(null, "Ignorar", "Sin usuario");
        await service.Enviar("   ", "Ignorar", "Usuario en blanco");

        await service.Enviar(usuario.Id, "Aviso importante", "Se guardó aunque falló SignalR");

        var lista = await service.GetList(usuario.Id);
        Assert.Single(lista);
        Assert.Equal("Aviso importante", lista[0].Titulo);
    }

    [Fact]
    public async Task ContarNoLeidas_MarcarLeidaYMarcarTodasLeidas_DebeActualizarEstadosPorUsuario()
    {
        await using var factory = new SqliteContextFactory();
        var tiempoReal = new FakeNotificacionesTiempoReal();
        var service = new NotificacionesService(factory, tiempoReal);
        var usuario1 = await CrearUsuarioAsync(factory);
        var usuario2 = await CrearUsuarioAsync(factory);

        await service.Enviar(usuario1.Id, "Notif 1", "Mensaje 1");
        await service.Enviar(usuario1.Id, "Notif 2", "Mensaje 2");
        await service.Enviar(usuario2.Id, "Notif Ajena", "Mensaje de otro usuario");

        Assert.Equal(2, await service.ContarNoLeidas(usuario1.Id));
        Assert.Equal(1, await service.ContarNoLeidas(usuario2.Id));

        var listaU1 = await service.GetList(usuario1.Id);
        var primeraId = listaU1[0].NotificacionId;

        var intentoAjeno = await service.MarcarLeida(primeraId, usuario2.Id);
        Assert.False(intentoAjeno);
        Assert.Equal(2, await service.ContarNoLeidas(usuario1.Id));

        var marcada = await service.MarcarLeida(primeraId, usuario1.Id);
        Assert.True(marcada);
        Assert.Equal(1, await service.ContarNoLeidas(usuario1.Id));

        await service.MarcarTodasLeidas(usuario1.Id);
        Assert.Equal(0, await service.ContarNoLeidas(usuario1.Id));
        Assert.Equal(1, await service.ContarNoLeidas(usuario2.Id));
    }
}