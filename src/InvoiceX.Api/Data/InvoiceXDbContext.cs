using InvoiceX.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InvoiceX.Api.Data;

public sealed class InvoiceXDbContext(DbContextOptions<InvoiceXDbContext> options) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>().HasKey(x => x.Id);
        modelBuilder.Entity<Tenant>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Tenant>().Property(x => x.Email).HasMaxLength(254).IsRequired();
        modelBuilder.Entity<Tenant>().HasIndex(x => x.Email).IsUnique();

        modelBuilder.Entity<ApiKey>().HasKey(x => x.Id);
        modelBuilder.Entity<ApiKey>().Property(x => x.Name).HasMaxLength(80).IsRequired();
        modelBuilder.Entity<ApiKey>().Property(x => x.KeyHash).HasMaxLength(64).IsRequired();
        modelBuilder.Entity<ApiKey>().Property(x => x.KeyPrefix).HasMaxLength(16).IsRequired();
        modelBuilder.Entity<ApiKey>().HasIndex(x => x.KeyHash).IsUnique();
        modelBuilder.Entity<Tenant>().HasMany(x => x.ApiKeys).WithOne()
            .HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Invoice>().HasKey(x => x.Id);
        modelBuilder.Entity<Invoice>().Property(x => x.InvoiceNumber).HasMaxLength(40).IsRequired();
        modelBuilder.Entity<Invoice>().Property(x => x.Currency).HasMaxLength(3).IsRequired();
        modelBuilder.Entity<Invoice>().Property(x => x.CustomerName).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Invoice>().Property(x => x.CustomerEmail).HasMaxLength(254);
        modelBuilder.Entity<Invoice>().Property(x => x.CustomerAddress).HasMaxLength(500);
        modelBuilder.Entity<Invoice>().Property(x => x.Notes).HasMaxLength(1000);
        modelBuilder.Entity<Invoice>().Property(x => x.Subtotal).HasPrecision(18, 2);
        modelBuilder.Entity<Invoice>().Property(x => x.TaxTotal).HasPrecision(18, 2);
        modelBuilder.Entity<Invoice>().Property(x => x.Total).HasPrecision(18, 2);
        modelBuilder.Entity<Invoice>().HasIndex(x => new { x.TenantId, x.InvoiceNumber }).IsUnique();
        modelBuilder.Entity<Invoice>().HasIndex(x => new { x.TenantId, x.CreatedAt });
        modelBuilder.Entity<Invoice>().HasMany(x => x.Lines).WithOne()
            .HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvoiceLine>().HasKey(x => x.Id);
        modelBuilder.Entity<InvoiceLine>().Property(x => x.Description).HasMaxLength(250).IsRequired();
        modelBuilder.Entity<InvoiceLine>().Property(x => x.Quantity).HasPrecision(18, 3);
        modelBuilder.Entity<InvoiceLine>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        modelBuilder.Entity<InvoiceLine>().Property(x => x.TaxRate).HasPrecision(5, 2);
        modelBuilder.Entity<InvoiceLine>().Property(x => x.LineSubtotal).HasPrecision(18, 2);
        modelBuilder.Entity<InvoiceLine>().Property(x => x.TaxAmount).HasPrecision(18, 2);
        modelBuilder.Entity<InvoiceLine>().Property(x => x.LineTotal).HasPrecision(18, 2);
    }
}
