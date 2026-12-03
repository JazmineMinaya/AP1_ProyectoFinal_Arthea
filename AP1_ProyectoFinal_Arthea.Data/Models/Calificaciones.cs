using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AP1_ProyectoFinal_Arthea.Models;

public class Calificaciones
{
    [Key]
    public int CalificacionId { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Cliente inválido")]
    public int ClienteId { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Artista inválido")]
    public int ArtistaId { get; set; }
    public int? ObraId { get; set; }
    public int? PortafolioId { get; set; }
    public int? ServicioId { get; set; }
    public int? PedidoId { get; set; }

    [Required(ErrorMessage = "Seleccione una puntuación")]
    [Range(1, 5, ErrorMessage = "La valoración debe estar entre 1 y 5 estrellas")]
    public int Puntuacion { get; set; }

    [MaxLength(500, ErrorMessage = "El comentario no puede superar los 500 caracteres")]
    public string? Comentario { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    [ForeignKey("ClienteId")]
    public virtual Clientes? Cliente { get; set; }

    [ForeignKey("ArtistaId")]
    public virtual Artistas? Artista { get; set; }

    [ForeignKey("ObraId")]
    public virtual Obras? Obra { get; set; }

    [ForeignKey("PortafolioId")]
    public virtual Portafolios? Portafolio { get; set; }

    [ForeignKey("ServicioId")]
    public virtual Servicios? Servicio { get; set; }

    [ForeignKey("PedidoId")]
    public virtual Pedidos? Pedido { get; set; }
}