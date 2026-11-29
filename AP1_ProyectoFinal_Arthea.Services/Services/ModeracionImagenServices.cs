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
            return (false, "Error de configuración: faltan ContentSafety:Endpoint o ContentSafety:ApiKey en secrets.json.", null);

        var url = $"{endpoint.TrimEnd('/')}/contentsafety/image:analyze?api-version=2024-09-01";
        var payload = new
        {
            image = new { content = Convert.ToBase64String(bytes) },
            categories = new[] { "Sexual", "Violence", "SelfHarm", "Hate" }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Ocp-Apim-Subscription-Key", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        try
        {
            var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var detalle = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[Azure Content Safety Error {(int)response.StatusCode}]: {detalle}");
                return (false, "No se pudo verificar la seguridad de la imagen con Azure. Revise la clave y el endpoint.", null);
            }

            var json = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"[Azure Content Safety Respuesta]: {json}");

            using var doc = JsonDocument.Parse(json);

            foreach (var item in doc.RootElement.GetProperty("categoriesAnalysis").EnumerateArray())
            {
                var categoria = item.GetProperty("category").GetString();
                var severidad = item.GetProperty("severity").GetInt32(); // Escala Azure: 0, 2, 4, 6

                if (categoria == "Sexual" && severidad >= 2)
                    return (false, "La imagen seleccionada contiene contenido explícito o sexual y no está permitida en Arthea.", null);

                if (categoria == "Violence" && severidad >= 2)
                    return (false, "La imagen seleccionada contiene violencia o contenido gráfico y no está permitida en Arthea.", null);

                if (categoria == "SelfHarm" && severidad >= 2)
                    return (false, "La imagen seleccionada contiene contenido sensible y no está permitida en Arthea.", null);

                if (categoria == "Hate" && severidad >= 2)
                    return (false, "La imagen seleccionada infringe las normas de contenido de Arthea.", null);
            }

            return (true, string.Empty, bytes);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Azure Content Safety Excepción]: {ex.Message}");
            return (false, "Error de conexión al analizar la imagen. Intente nuevamente.", null);
        }
    }
}