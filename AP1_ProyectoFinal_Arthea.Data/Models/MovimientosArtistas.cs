using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AP1_ProyectoFinal_Arthea.Models;

public class MovimientosArtistas
{
    [Key]
    public int MovimientoId { get; set; }

    public int ArtistaId { get; set; }

    public int ReembolsoDetalleId { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    [Required]
    [StringLength(50)]
    public string Tipo { get; set; } = "Cargo";

    [Required]
    [StringLength(500)]
    public string Concepto { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Monto { get; set; }

    [ForeignKey(nameof(ArtistaId))]
    public Artistas? Artista { get; set; }

    [ForeignKey(nameof(ReembolsoDetalleId))]
    public ReembolsosDetalle? ReembolsoDetalle { get; set; }
}
