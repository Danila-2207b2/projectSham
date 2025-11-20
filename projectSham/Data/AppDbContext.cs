using Microsoft.EntityFrameworkCore;
using projectSham.Models;

namespace projectSham.Data;

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Book> Books => Set<Book>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite("Data Source=library.db");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasMany(u => u.BorrowedBooks)
            .WithOne(b => b.IssuedToUser)
            .HasForeignKey(b => b.IssuedToUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Book>()
            .Property(b => b.Status)
            .HasConversion<string>();
    }
}

