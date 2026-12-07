using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class ReembolsosServiceTest
{
    [Theory]
    [InlineData(1000, 1, 500)]
    [InlineData(5000, 1, 2500)]
    [InlineData(4500, 2, 4500)]
    [InlineData(3500, 1, 1750)]
    [InlineData(1500, 3, 2250)]
    [InlineData(100.01, 1, 50.01)]
    [InlineData(0, 1, 0)]
    [InlineData(1000, 0, 0)]
    public void CalcularMontoReembolso_DebeRetornarCincuentaPorCiento(double precio, int cantidad, double esperado)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var detalle = new PedidosDetalle
        {
            Precio = precio,
            Cantidad = cantidad
        };

        var resultado = service.CalcularMontoReembolso(detalle);

        Assert.Equal(Math.Round(Convert.ToDecimal(esperado), 2, MidpointRounding.AwayFromZero), resultado);
    }

    private Reembolsos CrearSolicitud()
    {
        return new Reembolsos
        {
            PedidoId = 1,
            Fecha = DateTime.Now,
            Motivo = "Artículo no recibido",
            Descripcion = "El artículo no fue recibido en la fecha prevista.",
            Estado = "Pendiente",
            ReembolsosDetalle = new List<ReembolsosDetalle>
            {
                new() { DetalleId = 1 }
            }
        };
    }

    [Fact]
    public async Task Guardar_UsuarioNoAutenticado_NoDebeRegistrarSolicitud()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new ReembolsosService(factory, null!, null!, new AutenticacionReembolsosTest());

        var solicitud = CrearSolicitud();

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);

        await using var contexto = factory.CreateDbContext();

        Assert.Empty(await contexto.Reembolsos.ToListAsync());
    }

    [Theory]
    [InlineData("Administrador")]
    [InlineData("Artista")]
    public async Task Guardar_RolNoPermitido_NoDebeRegistrarSolicitud(string rol)
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new ReembolsosService(factory, null!, null!, new AutenticacionReembolsosTest(rol));

        var solicitud = CrearSolicitud();

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);

        await using var contexto = factory.CreateDbContext();

        Assert.Empty(await contexto.Reembolsos.ToListAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Motivo no permitido")]
    public async Task Guardar_MotivoInvalido_NoDebeRegistrarSolicitud(string motivo)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.Motivo = motivo;

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Guardar_DescripcionVacia_NoDebeRegistrarSolicitud(string descripcion)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.Descripcion = descripcion;

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Fact]
    public async Task Guardar_DescripcionMayorDeMilCaracteres_NoDebeRegistrarSolicitud()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.Descripcion = new string('A', 1001);

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Fact]
    public async Task Guardar_PedidoInvalido_NoDebeRegistrarSolicitud()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.PedidoId = 0;

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Fact]
    public async Task Guardar_SinDetalles_NoDebeRegistrarSolicitud()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.ReembolsosDetalle.Clear();

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Fact]
    public async Task Guardar_DetallesDuplicados_NoDebeRegistrarSolicitud()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();

        solicitud.ReembolsosDetalle.Add(new ReembolsosDetalle { DetalleId = 1 });

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Theory]
    [InlineData("Artículo dañado")]
    [InlineData("Artículo diferente al solicitado")]
    [InlineData("Servicio incompleto")]
    [InlineData("Otro")]
    public async Task Guardar_SinEvidenciaObligatoria_NoDebeRegistrarSolicitud(string motivo)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.Motivo = motivo;

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("imagen.jpg")]
    [InlineData("data:image/png;base64,INVALIDO")]
    [InlineData("data:image/gif;base64,AAAAAAAAAAAAAAAA")]
    [InlineData("data:image/png;base64,AAAAAAAAAAAAAAAA")]
    public async Task Guardar_EvidenciaInvalida_NoDebeRegistrarSolicitud(string imagen)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.Motivo = "Artículo dañado";

        solicitud.Evidencias.Add(new ReembolsosEvidencias { Imagen = imagen });

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Fact]
    public async Task Guardar_MasDeTresEvidencias_NoDebeRegistrarSolicitud()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.Motivo = "Artículo dañado";

        for (int i = 0; i < 4; i++)
        {
            solicitud.Evidencias.Add(new ReembolsosEvidencias
            {
                Imagen = "data:image/png;base64,iVBORw0KGgoAAAAA"
            });
        }

        await service.Guardar(solicitud);

        Assert.Equal(0, solicitud.ReembolsoId);
    }

    [Fact]
    public async Task Modificar_SolicitudConDescripcionInvalida_DebeRechazarse()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var solicitud = CrearSolicitud();
        solicitud.ReembolsoId = 1;
        solicitud.Descripcion = string.Empty;
        solicitud.MontoSolicitado = 500m;

        await service.Guardar(solicitud);

        Assert.Equal(500m, solicitud.MontoSolicitado);
    }

    [Fact]
    public async Task Eliminar_UsuarioNoAutenticado_DebeRechazarse()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest());

        var resultado = await service.Eliminar(1);

        Assert.NotNull(resultado);
    }

    [Fact]
    public async Task Eliminar_SolicitudInexistente_NoDebeEliminarRegistros()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new ReembolsosService(factory, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        await service.Eliminar(999);

        await using var contexto = factory.CreateDbContext();

        Assert.Empty(await contexto.Reembolsos.ToListAsync());
    }

    [Fact]
    public async Task Buscar_SolicitudInexistente_DebeRetornarNulo()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new ReembolsosService(factory, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var resultado = await service.Buscar(999);

        Assert.Null(resultado.Value);
    }

    [Fact]
    public async Task Buscar_UsuarioDiferente_DebeRetornarNulo()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente", "cliente-1"));

        var resultado = await service.Buscar(1, "cliente-2");

        Assert.Null(resultado.Value);
    }

    [Fact]
    public async Task GetList_SinSolicitudes_DebeRetornarListaVacia()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new ReembolsosService(factory, null!, null!, new AutenticacionReembolsosTest("Cliente"));

        var resultado = await service.GetList(r => true);

        Assert.Empty(resultado.Value!);
    }

    [Fact]
    public async Task GetList_FiltrarPorEstadoYFecha_DebeRetornarListaVacia()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new ReembolsosService(factory, null!, null!, new AutenticacionReembolsosTest("Administrador"));

        var desde = DateTime.Today.AddDays(-7);
        var hasta = DateTime.Today.AddDays(1);

        var resultado = await service.GetList(r => r.Estado == "Pendiente" && r.Fecha >= desde && r.Fecha < hasta);

        Assert.Empty(resultado.Value!);
    }

    [Fact]
    public async Task GetDetallesElegibles_UsuarioDiferente_DebeRetornarListaVacia()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente", "cliente-1"));

        var resultado = await service.GetDetallesElegibles("cliente-2");

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task GetDetallesElegibles_SinPedidos_DebeRetornarListaVacia()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new ReembolsosService(factory, null!, null!, new AutenticacionReembolsosTest("Cliente", "cliente-1"));

        var resultado = await service.GetDetallesElegibles("cliente-1");

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task GetReembolsosCliente_UsuarioDiferente_DebeRetornarListaVacia()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest("Cliente", "cliente-1"));

        var resultado = await service.GetReembolsosCliente("cliente-2");

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task GetReembolsosCliente_SinSolicitudes_DebeRetornarListaVacia()
    {
        using var factory = new FabricaContextoReembolsosTest();
        using var service = new ReembolsosService(factory, null!, null!, new AutenticacionReembolsosTest("Cliente", "cliente-1"));

        var resultado = await service.GetReembolsosCliente("cliente-1");

        Assert.Empty(resultado);
    }

    [Theory]
    [InlineData("Cliente")]
    [InlineData("Artista")]
    public async Task GetReembolsosAdministrador_RolNoPermitido_DebeRetornarListaVacia(string rol)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest(rol));

        var resultado = await service.GetReembolsosAdministrador();

        Assert.Empty(resultado);
    }

    [Theory]
    [InlineData("Cliente")]
    [InlineData("Artista")]
    public async Task IniciarRevision_RolNoPermitido_DebeRetornarFalso(string rol)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest(rol));

        var resultado = await service.IniciarRevision(1);

        Assert.False(resultado);
    }

    [Theory]
    [InlineData("Cliente")]
    [InlineData("Artista")]
    public async Task EvaluarSolicitud_RolNoPermitido_DebeRetornarFalso(string rol)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest(rol));

        var montos = new Dictionary<int, decimal> { { 1, 500m } };

        var resultado = await service.EvaluarSolicitud(1, montos, "Solicitud aprobada.");

        Assert.False(resultado);
    }

    [Theory]
    [InlineData("Cliente")]
    [InlineData("Artista")]
    public async Task EjecutarReembolso_RolNoPermitido_DebeRetornarFalso(string rol)
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest(rol));

        var resultado = await service.EjecutarReembolso(1);

        Assert.False(resultado);
    }

    [Fact]
    public async Task EjecutarReembolso_UsuarioNoAutenticado_DebeRetornarFalso()
    {
        using var service = new ReembolsosService(null!, null!, null!, new AutenticacionReembolsosTest());

        var resultado = await service.EjecutarReembolso(1);

        Assert.False(resultado);
    }

    [Fact]
    public async Task CambiarAutenticacion_DebeActualizarPermisos()
    {
        var autenticacion = new AutenticacionReembolsosTest("Cliente", "cliente-1");

        using var service = new ReembolsosService(null!, null!, null!, autenticacion);

        Assert.Empty(await service.GetDetallesElegibles("cliente-2"));

        autenticacion.CambiarUsuario("Artista", "artista-1");

        Assert.Empty(await service.GetDetallesElegibles("cliente-1"));
        Assert.False(await service.EjecutarReembolso(1));
    }
}
