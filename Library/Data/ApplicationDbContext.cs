using Library.Interfaces;
using Library.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Library.Data;

/// <summary>
/// Database context for the Library application, handling Identity and custom entities.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    /// <summary>
    /// SQL filter for soft-deleted entities. Used in filtered unique indexes to allow reuse of values after deletion.
    /// </summary>
    private const string SOFT_DELETE_FILTER = "\"IsDeleted\" = false";

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Books in the library catalog.
    /// </summary>
    public DbSet<Book> Books { get; set; } = null!;

    /// <summary>
    /// Physical instances (copies) of books in the library.
    /// </summary>
    public DbSet<BookInstance> BookInstances { get; set; } = null!;

    /// <summary>
    /// Records of book borrowing transactions.
    /// </summary>
    public DbSet<BorrowRecord> BorrowRecords { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Book entity
        modelBuilder.Entity<Book>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Genre)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Description)
                .HasMaxLength(2000);

            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Soft delete configuration
            entity.Property(e => e.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(e => e.DeletionReason)
                .HasMaxLength(1000);

            // Global query filter to exclude soft-deleted books
            entity.HasQueryFilter(b => !b.IsDeleted);

            // Index for common searches
            entity.HasIndex(e => e.Genre);
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.IsDeleted);
        });

        // Configure BookInstance entity
        modelBuilder.Entity<BookInstance>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.BookId)
                .IsRequired();

            entity.Property(e => e.InstanceCode)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.Status)
                .IsRequired()
                .HasDefaultValue(Models.Enums.BookInstanceStatus.Available);

            entity.Property(e => e.Notes)
                .HasMaxLength(1000);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Soft delete configuration
            entity.Property(e => e.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(e => e.DeletionReason)
                .HasMaxLength(1000);

            // Global query filter to exclude soft-deleted instances
            entity.HasQueryFilter(bi => !bi.IsDeleted);

            // Configure relationship with Book
            entity.HasOne(e => e.Book)
                .WithMany(b => b.Instances)
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Cascade); // When book is deleted, delete its instances

            // Indexes for performance
            entity.HasIndex(e => e.InstanceCode)
                .IsUnique()
                .HasFilter(SOFT_DELETE_FILTER); // Allow reusing instance codes after soft delete
            entity.HasIndex(e => e.BookId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.IsDeleted);
        });

        // Configure BorrowRecord entity
        modelBuilder.Entity<BorrowRecord>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.UserId)
                .IsRequired();

            entity.Property(e => e.BookInstanceId)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Configure relationships
            entity.HasOne(e => e.User)
                .WithMany(u => u.BorrowRecords)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict); // Prevent user deletion if they have borrow records

            entity.HasOne(e => e.BookInstance)
                .WithMany(bi => bi.BorrowRecords)
                .HasForeignKey(e => e.BookInstanceId)
                .OnDelete(DeleteBehavior.Restrict); // Prevent book instance deletion if it has borrow records

            entity.HasOne(e => e.ApprovedByLibrarian)
                .WithMany()
                .HasForeignKey(e => e.ApprovedByLibrarianId)
                .OnDelete(DeleteBehavior.Restrict); // Prevent librarian deletion if they approved requests

            entity.HasOne(e => e.ReturnConfirmedByLibrarian)
                .WithMany()
                .HasForeignKey(e => e.ReturnConfirmedByLibrarianId)
                .OnDelete(DeleteBehavior.Restrict); // Prevent librarian deletion if they confirmed returns

            // Indexes for common queries
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.BookInstanceId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.DueDate);
            entity.HasIndex(e => e.RequestStatus);
            entity.HasIndex(e => e.ApprovedByLibrarianId);
        });

        // Configure ApplicationUser entity
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(e => e.UserType)
                .IsRequired()
                .HasDefaultValue(Models.Enums.UserType.User);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(e => e.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(e => e.DeletionReason)
                .HasMaxLength(1000);

            // Global query filter to exclude soft-deleted users
            entity.HasQueryFilter(u => !u.IsDeleted);

            // Index for user type queries
            entity.HasIndex(e => e.UserType);
            entity.HasIndex(e => e.IsDeleted);
        });
    }

    /// <summary>
    /// Override SaveChanges to automatically update UpdatedAt timestamps.
    /// </summary>
    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    /// <summary>
    /// Override SaveChangesAsync to automatically update UpdatedAt timestamps.
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Updates the CreatedAt and UpdatedAt properties for auditable entities.
    /// New entities only need to implement IAuditableEntity to get automatic timestamp management.
    /// </summary>
    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries<IAuditableEntity>();

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
            }

            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }
    }
}
