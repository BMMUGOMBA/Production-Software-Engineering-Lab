using ClaimsLab.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClaimsLab.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Document> Documents => Set<Document>();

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
    }
}