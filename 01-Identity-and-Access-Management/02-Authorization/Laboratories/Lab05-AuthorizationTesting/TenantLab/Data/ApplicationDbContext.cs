using ClaimsLab.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClaimsLab.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Document> Documents => Set<Document>();

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<TenantMembership> TenantMemberships =>
        Set<TenantMembership>();

    public DbSet<TenantAsset> TenantAssets =>
        Set<TenantAsset>();

    protected override void OnModelCreating(
        ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Document>(entity =>
        {
            entity.Property(d => d.Title)
                .IsRequired()
                .HasMaxLength(120);

            entity.Property(d => d.Content)
                .IsRequired()
                .HasMaxLength(5000);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(d => d.OwnerId);
        });

        builder.Entity<TenantMembership>(entity =>
{
    entity.HasKey(m => new
    {
        m.TenantId,
        m.UserId
    });

    entity.HasOne<Tenant>()
        .WithMany()
        .HasForeignKey(m => m.TenantId);

    entity.HasOne<ApplicationUser>()
        .WithMany()
        .HasForeignKey(m => m.UserId);
});

builder.Entity<TenantAsset>(entity =>
{
    entity.HasOne<Tenant>()
        .WithMany()
        .HasForeignKey(a => a.TenantId)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasIndex(a => a.TenantId);
});
    }
}