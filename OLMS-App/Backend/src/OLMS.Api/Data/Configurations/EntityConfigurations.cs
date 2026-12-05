using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OLMS.Api.Domain.Entities;

namespace OLMS.Api.Data.Configurations;

public class MembershipTypeConfiguration : IEntityTypeConfiguration<MembershipType>
{
    public void Configure(EntityTypeBuilder<MembershipType> builder)
    {
        builder.ToTable("MembershipTypes");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(m => m.Name).IsUnique();
        builder.Property(m => m.FineRatePerDay).HasPrecision(10, 2);
    }
}

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Name).IsRequired().HasMaxLength(150);
        builder.Property(u => u.UniversityId).IsRequired().HasMaxLength(50);
        builder.HasIndex(u => u.UniversityId).IsUnique();
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(512);
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(u => u.MembershipType)
            .WithMany(m => m.Users)
            .HasForeignKey(u => u.MembershipTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Title).IsRequired().HasMaxLength(250);
        builder.Property(b => b.Author).IsRequired().HasMaxLength(200);
        builder.Property(b => b.Isbn).IsRequired().HasMaxLength(32);
        builder.HasIndex(b => b.Isbn).IsUnique();
        builder.Property(b => b.Category).IsRequired().HasMaxLength(100);
        builder.Property(b => b.Language).IsRequired().HasMaxLength(60);
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(b => b.CoverImageUrl).HasMaxLength(500);

        builder.HasIndex(b => b.Title);
        builder.HasIndex(b => b.Author);
        builder.HasIndex(b => b.Category);
        builder.HasIndex(b => b.Language);
        builder.HasIndex(b => b.Year);
        builder.HasIndex(b => b.Status);
    }
}

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(l => l.Book)
            .WithMany(b => b.Loans)
            .HasForeignKey(l => l.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Member)
            .WithMany(u => u.Loans)
            .HasForeignKey(l => l.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => l.BookId)
            .IsUnique()
            .HasFilter("[ReturnDate] IS NULL")
            .HasDatabaseName("UX_Loans_BookId_Active");

        builder.HasIndex(l => new { l.DueDate, l.Status });
        builder.HasIndex(l => l.MemberId);
    }
}

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.CreatedAt).HasColumnType("datetime2(7)").IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(r => r.Book)
            .WithMany(b => b.Reservations)
            .HasForeignKey(r => r.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Member)
            .WithMany(u => u.Reservations)
            .HasForeignKey(r => r.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.BookId, r.MemberId })
            .IsUnique()
            .HasFilter("[Status] IN ('Waiting', 'Ready')")
            .HasDatabaseName("UX_Reservations_BookId_MemberId_Open");

        builder.HasIndex(r => new { r.BookId, r.CreatedAt });
    }
}

public class FineConfiguration : IEntityTypeConfiguration<Fine>
{
    public void Configure(EntityTypeBuilder<Fine> builder)
    {
        builder.ToTable("Fines");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Amount).HasPrecision(10, 2);
        builder.Property(f => f.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasIndex(f => f.LoanId).IsUnique();
        builder.HasIndex(f => new { f.MemberId, f.Status });

        builder.HasOne(f => f.Loan)
            .WithOne(l => l.Fine)
            .HasForeignKey<Fine>(f => f.LoanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Member)
            .WithMany(u => u.Fines)
            .HasForeignKey(f => f.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Message).IsRequired().HasMaxLength(500);

        builder.HasIndex(n => new { n.MemberId, n.Read });

        builder.HasOne(n => n.Member)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(n => n.Reservation)
            .WithMany(r => r.Notifications)
            .HasForeignKey(n => n.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ValidUniversityIdConfiguration : IEntityTypeConfiguration<ValidUniversityId>
{
    public void Configure(EntityTypeBuilder<ValidUniversityId> builder)
    {
        builder.ToTable("ValidUniversityIds");
        builder.HasKey(v => v.UniversityId);
        builder.Property(v => v.UniversityId).IsRequired().HasMaxLength(50);
        builder.Property(v => v.StudentName).IsRequired().HasMaxLength(150);
    }
}
