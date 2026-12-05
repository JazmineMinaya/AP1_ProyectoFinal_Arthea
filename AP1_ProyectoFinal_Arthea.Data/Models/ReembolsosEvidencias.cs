using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AP1_ProyectoFinal_Arthea.Models;

public class ReembolsosEvidencias
{
    [Key]
    public int EvidenciaId { get; set; }

    public int ReembolsoId { get; set; }

    [Required(ErrorMessage = "Seleccione una imagen")]
    public string Imagen { get; set; } = string.Empty;

    [ForeignKey("ReembolsoId")]
    public virtual Reembolsos? Reembolso { get; set; }
}
