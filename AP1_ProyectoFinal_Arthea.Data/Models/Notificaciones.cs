using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AP1_ProyectoFinal_Arthea.Models;

public class Notificaciones
{
    [Key]
    public int NotificacionId { get; set; }

    [Required]
    public string UsuarioId { get; set; } = string.Empty;

    [ForeignKey(nameof(UsuarioId))]
    public Usuarios? Usuario { get; set; }

    [Required, StringLength(100)]
    public string Titulo { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string Mensaje { get; set; } = string.Empty;

    public DateTime Fecha { get; set; } = DateTime.Now;

    public bool Leida { get; set; } = false;

    public int? PedidoId { get; set; }
}
