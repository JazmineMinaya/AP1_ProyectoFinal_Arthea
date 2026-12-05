using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AP1_ProyectoFinal_Arthea.Models;

public class Reembolsos
{
    [Key]
    public int ReembolsoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un pedido")]
    public int PedidoId { get; set; }

    public int ClienteId { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Seleccione un motivo")]
    [StringLength(100)]
    public string Motivo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describa el inconveniente")]
    [StringLength(1000)]
    public string Descripcion { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal MontoSolicitado { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal MontoAprobado { get; set; }

    public string Estado { get; set; } = "Pendiente";

    public DateTime? FechaRespuesta { get; set; }
    public DateTime? FechaReembolso { get; set; }

    [StringLength(1000)]
    public string? ObservacionesAdministrador { get; set; }

    public string? AdministradorUsuarioId { get; set; }

    [ForeignKey("PedidoId")]
    public virtual Pedidos? Pedido { get; set; }

    [ForeignKey("ClienteId")]
    public virtual Clientes? Cliente { get; set; }

    [ForeignKey("AdministradorUsuarioId")]
    public virtual Usuarios? AdministradorUsuario { get; set; }

    public virtual ICollection<ReembolsosDetalle> ReembolsosDetalle { get; set; } = new List<ReembolsosDetalle>();

    public virtual ICollection<ReembolsosEvidencias> Evidencias { get; set; } = new List<ReembolsosEvidencias>();
}
