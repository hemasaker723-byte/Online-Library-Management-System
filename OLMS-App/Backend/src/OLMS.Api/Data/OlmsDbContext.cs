using Microsoft.EntityFrameworkCore;
using OLMS.Api.Domain.Entities;

namespace OLMS.Api.Data;

public class OlmsDbContext : DbContext
{
    public OlmsDbContext(DbContextOptions<OlmsDbContext> options) : base(options) { }

    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Fine> Fines => Set<Fine>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ValidUniversityId> ValidUniversityIds => Set<ValidUniversityId>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OlmsDbContext).Assembly);
    }
}
