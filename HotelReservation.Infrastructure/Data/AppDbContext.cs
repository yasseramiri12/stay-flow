using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Employe> Employes => Set<Employe>();
    public DbSet<TypeChambre> TypesChambre => Set<TypeChambre>();
    public DbSet<ImageChambre> ImagesChambre => Set<ImageChambre>();
    public DbSet<Chambre> Chambres => Set<Chambre>();
    public DbSet<NuitChambre> NuitsChambre => Set<NuitChambre>();
    public DbSet<RegleTarifaire> ReglesTarifaires => Set<RegleTarifaire>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Alerte> Alertes => Set<Alerte>();
    public DbSet<EmailOutbox> EmailOutbox => Set<EmailOutbox>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
    }
}