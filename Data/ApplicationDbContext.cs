using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using GaltaAgenda.Models;

namespace GaltaAgenda.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Disponibilidad> Disponibilidades { get; set; }
    public DbSet<BloqueoFecha> BloqueosFecha { get; set; }
    public DbSet<Reserva> Reservas { get; set; }
    public DbSet<ConfiguracionSistema> Configuraciones { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Configuración de Disponibilidad
        builder.Entity<Disponibilidad>(entity =>
        {
            entity.HasIndex(e => e.DiaSemana);
            entity.HasIndex(e => e.Activo);
        });

        // Configuración de Reserva
        builder.Entity<Reserva>(entity =>
        {
            entity.HasIndex(e => e.FechaHora);
            entity.HasIndex(e => e.Estado);
            entity.HasIndex(e => e.UsuarioId);
            
            entity.HasOne(r => r.Usuario)
                  .WithMany(u => u.Reservas)
                  .HasForeignKey(r => r.UsuarioId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuración de BloqueoFecha
        builder.Entity<BloqueoFecha>(entity =>
        {
            entity.HasIndex(e => e.Fecha);
        });

        // Configuración de ConfiguracionSistema
        builder.Entity<ConfiguracionSistema>(entity =>
        {
            entity.HasIndex(e => e.Clave).IsUnique();
        });

        // Datos iniciales
        SeedData(builder);
    }

    private static void SeedData(ModelBuilder builder)
    {
        // Configuraciones por defecto
        builder.Entity<ConfiguracionSistema>().HasData(
            new ConfiguracionSistema 
            { 
                Id = 1, 
                Clave = "NombreNegocio", 
                Valor = "GALTA Agenda", 
                Descripcion = "Nombre del negocio" 
            },
            new ConfiguracionSistema 
            { 
                Id = 2, 
                Clave = "EmailNotificaciones", 
                Valor = "contacto@galta.cl", 
                Descripcion = "Email para recibir notificaciones" 
            },
            new ConfiguracionSistema 
            { 
                Id = 3, 
                Clave = "DiasAnticipacionMinima", 
                Valor = "1", 
                Descripcion = "Días mínimos de anticipación para agendar" 
            },
            new ConfiguracionSistema 
            { 
                Id = 4, 
                Clave = "DiasAnticipacionMaxima", 
                Valor = "30", 
                Descripcion = "Días máximos de anticipación para agendar" 
            }
        );

        // Disponibilidad por defecto (Lunes a Viernes, 9:00 - 18:00)
        builder.Entity<Disponibilidad>().HasData(
            new Disponibilidad { Id = 1, DiaSemana = DayOfWeek.Monday, HoraInicio = new TimeSpan(9, 0, 0), HoraFin = new TimeSpan(18, 0, 0), DuracionMinutos = 60 },
            new Disponibilidad { Id = 2, DiaSemana = DayOfWeek.Tuesday, HoraInicio = new TimeSpan(9, 0, 0), HoraFin = new TimeSpan(18, 0, 0), DuracionMinutos = 60 },
            new Disponibilidad { Id = 3, DiaSemana = DayOfWeek.Wednesday, HoraInicio = new TimeSpan(9, 0, 0), HoraFin = new TimeSpan(18, 0, 0), DuracionMinutos = 60 },
            new Disponibilidad { Id = 4, DiaSemana = DayOfWeek.Thursday, HoraInicio = new TimeSpan(9, 0, 0), HoraFin = new TimeSpan(18, 0, 0), DuracionMinutos = 60 },
            new Disponibilidad { Id = 5, DiaSemana = DayOfWeek.Friday, HoraInicio = new TimeSpan(9, 0, 0), HoraFin = new TimeSpan(18, 0, 0), DuracionMinutos = 60 }
        );
    }
}
