using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using RapidPay.Infrastructure.Entities;

namespace RapidPay.Infrastructure.Data
{
    public class RapidPayDbContext : DbContext
    {
        public RapidPayDbContext(DbContextOptions<RapidPayDbContext> options) : base(options) { }

        public DbSet<Card> Cards => Set<Card>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<User> Users => Set<User>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Card>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.CardNumber)
                    .IsRequired()
                    .HasMaxLength(15);
                entity.HasIndex(e => e.CardNumber)
                    .IsUnique();
                entity.Property(e => e.Balance)
                    .HasPrecision(18, 2);
                entity.Property(e => e.CreatedAt)
                    .IsRequired();
                entity.Property(e => e.UpdatedAt)
                    .IsRequired();
            });

            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Amount)
                    .HasPrecision(18, 2);
                entity.Property(e => e.Fee)
                    .HasPrecision(18, 2);
                entity.Property(e => e.TotalCharge)
                    .HasPrecision(18, 2);
                entity.Property(e => e.BalanceAfter)
                    .HasPrecision(18, 2);
                entity.Property(e => e.TransactionDate)
                    .IsRequired();
                entity.Property(e => e.TransactionType)
                    .HasMaxLength(50);

                entity.HasOne(t => t.Card)
                    .WithMany(c => c.Transactions)
                    .HasForeignKey(t => t.CardId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(t => t.CardId);
                entity.HasIndex(t => t.TransactionDate);
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Username)
                    .IsRequired()
                    .HasMaxLength(100);
                entity.HasIndex(e => e.Username)
                    .IsUnique();
                entity.Property(e => e.PasswordHash)
                    .IsRequired();
            });

            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    Username = "admin",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                    CreatedAt = DateTime.UtcNow,
                    LastLoginAt = DateTime.UtcNow
                }
            );
        }
    }
}
