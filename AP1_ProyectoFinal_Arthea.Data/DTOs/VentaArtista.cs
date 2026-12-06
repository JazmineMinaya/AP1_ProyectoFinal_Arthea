namespace AP1_ProyectoFinal_Arthea.Data.DTOs;

public class VentaArtista
{
    public int PedidoId { get; set; }
    public int DetalleId { get; set; }
    public string Comprador { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public string Articulo { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal Precio { get; set; }
    public decimal Subtotal { get; set; }
    public decimal? PorcentajeComision { get; set; }
    public decimal? MontoComision { get; set; }
    public decimal? IngresoArtista { get; set; }
    public decimal MontoReembolsado { get; set; }
    public decimal CargoReembolso { get; set; }
    public decimal? IngresoNeto { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoPedido { get; set; } = string.Empty;
    public string EstadoPago { get; set; } = string.Empty;
    public string? Factura { get; set; }
    public DateTime? FechaFactura { get; set; }
    public string? EstadoFactura { get; set; }
    public DateTime? FechaPago { get; set; }
    public DateTime? FechaEntrega { get; set; }
    public DateTime? FechaPrevistaLlegada { get; set; }
    public DateTime? FechaLimiteReembolso { get; set; }
    public DateTime? FechaCompletado { get; set; }
}
