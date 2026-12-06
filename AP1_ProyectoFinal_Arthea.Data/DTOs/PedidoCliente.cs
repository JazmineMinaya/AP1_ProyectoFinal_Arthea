namespace AP1_ProyectoFinal_Arthea.Data.DTOs;

public class PedidoCliente
{
    public int PedidoId { get; set; }
    public int DetalleId { get; set; }
    public DateTime Fecha { get; set; }
    public string Articulo { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal Precio { get; set; }
    public decimal Subtotal { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoPago { get; set; } = string.Empty;
    public string EstadoPedido { get; set; } = string.Empty;
    public string? Requerimientos { get; set; }
    public string? ModalidadEntrega { get; set; }
    public string? DireccionEntrega { get; set; }
    public string? MedioEntrega { get; set; }
    public string? ContactoEntrega { get; set; }
    public DateTime? FechaPago { get; set; }
    public DateTime? FechaEntrega { get; set; }
    public DateTime? FechaPrevistaLlegada { get; set; }
    public DateTime? FechaLimiteReembolso { get; set; }
    public DateTime? FechaCompletado { get; set; }
}
