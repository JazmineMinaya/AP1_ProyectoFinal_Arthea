using AP1_ProyectoFinal_Arthea.Services;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text;

namespace AP1_ProyectoFinal_Arthea.Tests.Services;

public class ModeracionImagenServiceTests
{
    private sealed class FakeBrowserFile(string name, string contentType, byte[] content) : IBrowserFile
    {
        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size => content.Length;
        public string ContentType => contentType;

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            if (content.Length > maxAllowedSize)
                throw new IOException("El archivo supera el tamaño máximo permitido.");

            return new MemoryStream(content);
        }
    }

    private sealed class FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(responder(request));
    }

    private static IConfiguration CrearConfiguracion(bool conCredenciales = true)
    {
        var datos = conCredenciales
            ? new Dictionary<string, string?>
            {
                ["ContentSafety:Endpoint"] = "https://arthea-test.cognitiveservices.azure.com/",
                ["ContentSafety:ApiKey"] = "clave-prueba-123"
            }
            : new Dictionary<string, string?>();

        return new ConfigurationBuilder()
            .AddInMemoryCollection(datos)
            .Build();
    }

    [Fact]
    public async Task ValidarArchivoAsync_FormatoNoPermitido_DebeRechazarSinLlamarAzure()
    {
        var llamoRed = false;
        var handler = new FakeHttpMessageHandler(_ =>
        {
            llamoRed = true;
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var service = new ModeracionImagenService(CrearConfiguracion(), new HttpClient(handler));
        var archivo = new FakeBrowserFile("animacion.gif", "image/gif", [1, 2, 3, 4]);

        var (esValida, mensaje, bytes) = await service.ValidarArchivoAsync(archivo);

        Assert.False(esValida);
        Assert.Contains("JPG, JPEG y PNG", mensaje);
        Assert.Null(bytes);
        Assert.False(llamoRed);
    }

    [Fact]
    public async Task ValidarArchivoAsync_SuperaTamanoMaximo_DebeRechazarSinLlamarAzure()
    {
        var llamoRed = false;
        var handler = new FakeHttpMessageHandler(_ =>
        {
            llamoRed = true;
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var service = new ModeracionImagenService(CrearConfiguracion(), new HttpClient(handler));
        var bytesGrandes = new byte[1024];
        var archivo = new FakeBrowserFile("grande.jpg", "image/jpeg", bytesGrandes);

        var (esValida, mensaje, bytes) = await service.ValidarArchivoAsync(archivo, maxBytes: 512);

        Assert.False(esValida);
        Assert.Contains("5 MB", mensaje);
        Assert.Null(bytes);
        Assert.False(llamoRed);
    }

    [Fact]
    public async Task ValidarArchivoAsync_SinCredencialesConfiguradas_DebeRetornarErrorDeConfiguracion()
    {
        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var service = new ModeracionImagenService(CrearConfiguracion(conCredenciales: false), new HttpClient(handler));
        var archivo = new FakeBrowserFile("obra.png", "image/png", [10, 20, 30]);

        var (esValida, mensaje, bytes) = await service.ValidarArchivoAsync(archivo);

        Assert.False(esValida);
        Assert.Contains("secrets.json", mensaje);
        Assert.Null(bytes);
    }

    [Fact]
    public async Task ValidarArchivoAsync_SeveridadCeroEnAzure_DebeAprobarYRetornarBytes()
    {
        const string jsonRespuesta = """
        {
          "categoriesAnalysis": [
            { "category": "Sexual", "severity": 0 },
            { "category": "Violence", "severity": 0 },
            { "category": "SelfHarm", "severity": 0 },
            { "category": "Hate", "severity": 0 }
          ]
        }
        """;

        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jsonRespuesta, Encoding.UTF8, "application/json")
        });
        var service = new ModeracionImagenService(CrearConfiguracion(), new HttpClient(handler));
        byte[] contenidoEsperado = [0x89, 0x50, 0x4E, 0x47];
        var archivo = new FakeBrowserFile("paisaje.png", "image/png", contenidoEsperado);

        var (esValida, mensaje, bytes) = await service.ValidarArchivoAsync(archivo);

        Assert.True(esValida);
        Assert.Equal(string.Empty, mensaje);
        Assert.Equal(contenidoEsperado, bytes);
    }

    [Theory]
    [InlineData("Sexual", 2, "explícito o sexual")]
    [InlineData("Violence", 4, "violencia o contenido gráfico")]
    [InlineData("SelfHarm", 2, "contenido sensible")]
    [InlineData("Hate", 6, "normas de contenido")]
    public async Task ValidarArchivoAsync_SeveridadMayorOIgualADos_DebeBloquearImagen(
        string categoria, int severidad, string fragmentoEsperado)
    {
        var jsonRespuesta = $$"""
        {
          "categoriesAnalysis": [
            { "category": "{{categoria}}", "severity": {{severidad}} }
          ]
        }
        """;

        var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(jsonRespuesta, Encoding.UTF8, "application/json")
        });
        var service = new ModeracionImagenService(CrearConfiguracion(), new HttpClient(handler));
        var archivo = new FakeBrowserFile("prueba.jpg", "image/jpeg", [1, 2, 3]);

        var (esValida, mensaje, bytes) = await service.ValidarArchivoAsync(archivo);

        Assert.False(esValida);
        Assert.Contains(fragmentoEsperado, mensaje);
        Assert.Null(bytes);
    }
}