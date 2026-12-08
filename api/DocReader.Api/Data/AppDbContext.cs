using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DocReader.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<DocumentRecord> Documents => Set<DocumentRecord>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<SavedResult> SavedResults => Set<SavedResult>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<DocumentRecord>(entity =>
        {
            entity.HasIndex(d => d.UserId);
            entity.Property(d => d.Type).HasConversion<string>();
            entity.Property(d => d.Total).HasPrecision(18, 2);

            // Deleting a document also deletes its kept file.
            entity.HasOne(d => d.File)
                .WithOne()
                .HasForeignKey<StoredFile>(f => f.DocumentRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SavedResult>().HasIndex(r => r.FileHash).IsUnique();

        builder.Entity<UserSettings>(entity =>
        {
            entity.HasKey(s => s.UserId);
            entity.Property(s => s.TransactionLimit).HasPrecision(18, 2);
        });
    }
}
