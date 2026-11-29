#nullable enable

using DemoCrm.Models;
using Microsoft.EntityFrameworkCore;

namespace DemoCrm.Data;

/// <summary>
/// EF Core context for the CRM domain model and local user accounts.
/// </summary>
public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();

    public DbSet<Contact> Contacts => Set<Contact>();

    public DbSet<Deal> Deals => Set<Deal>();

    public DbSet<DealItem> DealItems => Set<DealItem>();

    public DbSet<ProductGroup> ProductGroups => Set<ProductGroup>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<CustomerFilterAsset> CustomerFilterAssets => Set<CustomerFilterAsset>();

    public DbSet<Activity> Activities => Set<Activity>();

    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.Role)
                .HasConversion<string>()
                .HasMaxLength(20);
            entity.Property(e => e.JobTitle).HasMaxLength(100);
            entity.Property(e => e.MonthlySalesQuota)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(50000m);
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Industry).HasMaxLength(100);
            entity.Property(e => e.Website).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.TaxId).HasMaxLength(50);

            // Contacts may exist without a company; keep them when the company is deleted.
            entity.HasMany(e => e.Contacts)
                .WithOne(e => e.Company)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.SetNull);

            // Deals always belong to a company.
            entity.HasMany(e => e.Deals)
                .WithOne(e => e.Company)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Contact>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.JobTitle).HasMaxLength(100);
            entity.HasIndex(e => e.CompanyId);

            // Activities always belong to a contact.
            entity.HasMany(e => e.Activities)
                .WithOne(e => e.Contact)
                .HasForeignKey(e => e.ContactId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Deal>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PurchaseOrderNumber).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.EstimatedCost)
                .HasColumnType("decimal(18,2)")
                .HasDefaultValue(0m);
            entity.Ignore(e => e.GrossProfit);
            entity.Ignore(e => e.MarginPercentage);
            entity.HasIndex(e => e.PurchaseOrderNumber);
            entity.HasIndex(e => e.CompanyId);
            entity.HasIndex(e => e.ContactId);
            entity.HasIndex(e => new { e.Stage, e.UpdatedAtUtc });

            // A deal may outlive its primary contact.
            entity.HasOne(e => e.Contact)
                .WithMany()
                .HasForeignKey(e => e.ContactId)
                .OnDelete(DeleteBehavior.SetNull);

            // Line items belong to their order and disappear with it.
            entity.HasMany(e => e.Items)
                .WithOne(e => e.Deal)
                .HasForeignKey(e => e.DealId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProductGroup>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.GroupCode).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.GroupCode).IsUnique();

            // Keep historic catalogue categories referenced by products.
            entity.HasMany(e => e.Products)
                .WithOne(e => e.ProductGroup)
                .HasForeignKey(e => e.ProductGroupId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ItemCode).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.DefaultUnitCost).HasColumnType("decimal(18,2)");
            entity.Property(e => e.DefaultSalePrice).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
            entity.Property(e => e.GalleryImagesJson).HasMaxLength(2000);
            entity.Property(e => e.IsStorefrontVisible).HasDefaultValue(true);
            entity.HasIndex(e => e.ItemCode).IsUnique();
            entity.HasIndex(e => e.IsStorefrontVisible);
            entity.HasIndex(e => e.ProductGroupId);
            entity.HasIndex(e => e.ReplacementProductId);

            // A product with sales history cannot be deleted from the catalogue.
            entity.HasMany(e => e.DealItems)
                .WithOne(e => e.Product)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // A device points at its matching cartridge; restrict so deleting a
            // cartridge referenced by installed devices is blocked explicitly.
            entity.HasOne(e => e.ReplacementProduct)
                .WithMany()
                .HasForeignKey(e => e.ReplacementProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerFilterAsset>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.CompanyId);
            entity.HasIndex(e => e.NextFilterDueDate);
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(e => e.Company)
                .WithMany()
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Contact)
                .WithMany()
                .HasForeignKey(e => e.ContactId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.DeviceProduct)
                .WithMany()
                .HasForeignKey(e => e.DeviceProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ReplacementProduct)
                .WithMany()
                .HasForeignKey(e => e.ReplacementProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DealItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UnitCost).HasColumnType("decimal(18,2)");
            entity.Property(e => e.UnitSalePrice).HasColumnType("decimal(18,2)");
            entity.HasIndex(e => e.ProductId);
            entity.HasIndex(e => e.DealId);
        });

        modelBuilder.Entity<Activity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(200);
            entity.HasIndex(e => e.ContactId);
        });
    }
}
