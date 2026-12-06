using AP1_ProyectoFinal_Arthea.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AP1_ProyectoFinal_Arthea.Context;

public class Contexto : IdentityDbContext<Usuarios>
{
    public Contexto(DbContextOptions<Contexto> options) : base(options) { }

    public DbSet<Administradores> Administradores { get; set; }
    public DbSet<Artistas> Artistas { get; set; }
    public DbSet<Servicios> Servicios { get; set; }
    public DbSet<Clientes> Clientes { get; set; }
    public DbSet<Obras> Obras { get; set; }
    public DbSet<Pedidos> Pedidos { get; set; }
    public DbSet<PedidosDetalle> PedidosDetalles { get; set; }
    public DbSet<PedidosReferencias> PedidosReferencias { get; set; }
    public DbSet<Facturas> Facturas { get; set; }
    public DbSet<Portafolios> Portafolios { get; set; }
    public DbSet<PortafoliosDetalle> PortafoliosDetalle { get; set; }
    public DbSet<Notificaciones> Notificaciones { get; set; }
    public DbSet<Calificaciones> Calificaciones { get; set; }
    public DbSet<Reembolsos> Reembolsos { get; set; }
    public DbSet<ReembolsosDetalle> ReembolsosDetalles { get; set; }
    public DbSet<ReembolsosEvidencias> ReembolsosEvidencias { get; set; }
    public DbSet<MovimientosArtistas> MovimientosArtistas { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Pedidos>()
            .HasOne(p => p.Cliente)
            .WithMany()
            .HasForeignKey(p => p.ClienteId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Pedidos>()
            .HasOne(p => p.Usuario)
            .WithMany()
            .HasForeignKey(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PedidosDetalle>()
            .HasOne(d => d.Pedido)
            .WithMany(p => p.PedidosDetalle)
            .HasForeignKey(d => d.PedidoId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PedidosReferencias>()
            .HasOne(r => r.Detalle)
            .WithMany(d => d.Referencias)
            .HasForeignKey(r => r.DetalleId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PedidosDetalle>()
            .HasOne(d => d.Servicio)
            .WithMany()
            .HasForeignKey(d => d.ServicioId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PedidosDetalle>()
            .HasOne(d => d.Obra)
            .WithMany()
            .HasForeignKey(d => d.ObraId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PedidosDetalle>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_PedidosDetalle_Tipo",
                "([ServicioId] IS NOT NULL AND [ObraId] IS NULL) OR ([ServicioId] IS NULL AND [ObraId] IS NOT NULL)"
            ));

        modelBuilder.Entity<Pedidos>()
            .HasOne(p => p.Factura)
            .WithOne(f => f.Pedido)
            .HasForeignKey<Facturas>(f => f.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PortafoliosDetalle>()
            .HasOne(d => d.Obra)
            .WithMany()
            .HasForeignKey(d => d.ObraId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PortafoliosDetalle>()
            .HasOne(d => d.Portafolio)
            .WithMany(p => p.PortafoliosDetalle)
            .HasForeignKey(d => d.PortafolioId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Notificaciones>()
            .HasOne(n => n.Usuario)
            .WithMany()
            .HasForeignKey(n => n.UsuarioId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Calificaciones>()
            .HasOne(c => c.Cliente)
            .WithMany()
            .HasForeignKey(c => c.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Calificaciones>()
            .HasOne(c => c.Artista)
            .WithMany()
            .HasForeignKey(c => c.ArtistaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Calificaciones>()
            .HasIndex(c => new { c.ClienteId, c.ObraId })
            .HasFilter("[ObraId] IS NOT NULL")
            .IsUnique();

        modelBuilder.Entity<Calificaciones>()
            .HasIndex(c => new { c.ClienteId, c.PortafolioId })
            .HasFilter("[PortafolioId] IS NOT NULL")
            .IsUnique();

        modelBuilder.Entity<Calificaciones>()
            .HasIndex(c => new { c.ClienteId, c.ServicioId, c.PedidoId })
            .HasFilter("[ServicioId] IS NOT NULL AND [PedidoId] IS NOT NULL")
            .IsUnique();

        modelBuilder.Entity<Calificaciones>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_Calificaciones_Puntuacion", "[Puntuacion] BETWEEN 1 AND 5");

                t.HasCheckConstraint("CK_Calificaciones_Tipo",
                    "([ObraId] IS NOT NULL AND [PortafolioId] IS NULL AND [ServicioId] IS NULL AND [PedidoId] IS NULL) OR " +
                    "([ObraId] IS NULL AND [PortafolioId] IS NOT NULL AND [ServicioId] IS NULL AND [PedidoId] IS NULL) OR " +
                    "([ObraId] IS NULL AND [PortafolioId] IS NULL AND [ServicioId] IS NOT NULL AND [PedidoId] IS NOT NULL) OR " +
                    "([ObraId] IS NULL AND [PortafolioId] IS NULL AND [ServicioId] IS NULL AND [PedidoId] IS NOT NULL)");
            });

        // Reembolsos
        modelBuilder.Entity<Reembolsos>()
            .HasOne(r => r.Pedido)
            .WithMany()
            .HasForeignKey(r => r.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Reembolsos>()
            .HasOne(r => r.Cliente)
            .WithMany()
            .HasForeignKey(r => r.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Reembolsos>()
            .HasOne(r => r.AdministradorUsuario)
            .WithMany()
            .HasForeignKey(r => r.AdministradorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // Detalles de reembolso
        modelBuilder.Entity<ReembolsosDetalle>()
            .HasOne(d => d.Reembolso)
            .WithMany(r => r.ReembolsosDetalle)
            .HasForeignKey(d => d.ReembolsoId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ReembolsosDetalle>()
            .HasOne(d => d.Detalle)
            .WithMany()
            .HasForeignKey(d => d.DetalleId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ReembolsosDetalle>()
            .HasIndex(d => new { d.ReembolsoId, d.DetalleId })
            .IsUnique();

        modelBuilder.Entity<ReembolsosDetalle>()
            .HasIndex(d => d.DetalleId);

        // Evidencias de reembolso
        modelBuilder.Entity<ReembolsosEvidencias>()
            .HasOne(e => e.Reembolso)
            .WithMany(r => r.Evidencias)
            .HasForeignKey(e => e.ReembolsoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Movimientos de artistas
        modelBuilder.Entity<MovimientosArtistas>()
            .HasOne(m => m.Artista)
            .WithMany()
            .HasForeignKey(m => m.ArtistaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MovimientosArtistas>()
            .HasOne(m => m.ReembolsoDetalle)
            .WithMany()
            .HasForeignKey(m => m.ReembolsoDetalleId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MovimientosArtistas>()
            .HasIndex(m => m.ReembolsoDetalleId)
            .IsUnique();
    }
}
