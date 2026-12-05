using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AP1_ProyectoFinal_Arthea.Models;

public class ReembolsosDetalle
{
    [Key]
    public int ReembolsoDetalleId { get; set; }

    public int ReembolsoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un artículo")]
    public int DetalleId { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? PorcentajeReembolso { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal MontoSolicitado { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal MontoAprobado { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? MontoReembolsoArthea { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? MontoReembolsoArtista { get; set; }

    public string Estado { get; set; } = "Pendiente";

    [ForeignKey("ReembolsoId")]
    public virtual Reembolsos? Reembolso { get; set; }

    [ForeignKey("DetalleId")]
    public virtual PedidosDetalle? Detalle { get; set; }
}
