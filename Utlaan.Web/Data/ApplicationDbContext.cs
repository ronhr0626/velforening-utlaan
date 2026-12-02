using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Utlaan.Core.Models;

namespace Utlaan.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext(options)
{
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<RetentionSettings> RetentionSettings => Set<RetentionSettings>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Item>(e =>
        {
            e.Property(i => i.Name).HasMaxLength(100).IsRequired();
            e.Property(i => i.Description).HasMaxLength(500);
        });

        builder.Entity<Loan>(e =>
        {
            e.Property(l => l.UserId).IsRequired();
            e.Property(l => l.BorrowerName).HasMaxLength(100);

            // Database-level guarantee: max one active loan per item
            e.HasIndex(l => l.ItemId)
                .IsUnique()
                .HasFilter("\"ReturnedAt\" IS NULL");
        });
    }
}
