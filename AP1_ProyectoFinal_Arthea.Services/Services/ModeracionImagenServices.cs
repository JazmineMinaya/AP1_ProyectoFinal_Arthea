using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

namespace AP1_ProyectoFinal_Arthea.Services;

public class ModeracionImagenService(IConfiguration configuration, HttpClient httpClient)
{
    public async Task<(bool EsValida, string Mensaje, byte[]? Bytes)> ValidarArchivoAsync(
        IBrowserFile imagen,
        long maxBytes = 5 * 1024 * 1024)
    {
        var formatosPermitidos = new[] { "image/jpeg", "image/png" };
        if (!formatosPermitidos.Contains(imagen.ContentType.ToLowerInvariant()))
            return (false, "Solo se permiten fotografías en formato JPG, JPEG y PNG.", null);

        if (imagen.Size > maxBytes)
            return (false, "La fotografía no puede superar los 5 MB.", null);

        using var memoria = new MemoryStream();
        await imagen.OpenReadStream(maxBytes).CopyToAsync(memoria);
        var bytes = memoria.ToArray();

        var endpoint = configuration["ContentSafety:Endpoint"];
        var apiKey = configuration["ContentSafety:ApiKey"];

        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey))
            return (true, string.Empty, bytes);

        var url = $"{endpoint.TrimEnd('/')}/contentsafety/image:analyze?api-version=2024-09-01";
        var payload = new
        {
            image = new { content = Convert.ToBase64String(bytes) },
            categories = new[] { "Sexual", "Violence" }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Ocp-Apim-Subscription-Key", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        try
        {
            var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return (false, "No se pudo verificar la seguridad de la imagen con el servidor. Intente nuevamente.", null);

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            foreach (var item in doc.RootElement.GetProperty("categoriesAnalysis").EnumerateArray())
            {
                var categoria = item.GetProperty("category").GetString();
                var severidad = item.GetProperty("severity").GetInt32(); // Escala de Azure: 0, 2, 4, 6

                if (categoria == "Sexual" && severidad >= 4)
                    return (false, "La imagen seleccionada contiene contenido explícito o pornográfico y no está permitida en Arthea.", null);

                if (categoria == "Violence" && severidad >= 4)
                    return (false, "La imagen seleccionada contiene violencia explícita y no está permitida en Arthea.", null);
            }

            return (true, string.Empty, bytes);
        }
        catch
        {
            return (false, "Ocurrió un error al analizar la imagen. Verifique su conexión e intente de nuevo.", null);
        }
    }
}