using BankingApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BankingApp.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<User> Users { get; set; }
        public DbSet<Account> Accounts { get; set; }

        public DbSet<Transaction> Transactions { get; set; }


        //protected override void OnModelCreating(ModelBuilder modelBuilder)
        //{
        //    modelBuilder.Entity<User>()
        //        .HasIndex(u => u.Email)
        //        .IsUnique();

        //    modelBuilder.Entity<User>()
        //        .Property(u => u.CreatedAt)
        //        .HasDefaultValueSql("GETUTCDATE()");
        //}

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuration User (existante)
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.FirstName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.LastName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.Email)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.HasIndex(e => e.Email)
                    .IsUnique();

                entity.Property(e => e.PhoneNumber)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(e => e.PasswordHash)
                    .IsRequired();

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            // Configuration Account
            modelBuilder.Entity<Account>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.AccountNumber)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.HasIndex(e => e.AccountNumber)
                    .IsUnique();

                entity.Property(e => e.AccountName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.Type)
                    .IsRequired()
                    .HasConversion<int>();

                entity.Property(e => e.Balance)
                    .IsRequired()
                    .HasPrecision(18, 2)
                    .HasDefaultValue(0);

                entity.Property(e => e.Currency)
                    .IsRequired()
                    .HasMaxLength(3)
                    .HasDefaultValue("EUR");

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Relation avec User
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            // Configuration Transaction (nouvelle)
            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.TransactionReference)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.HasIndex(e => e.TransactionReference)
                    .IsUnique();

                entity.Property(e => e.Type)
                    .IsRequired()
                    .HasConversion<int>();

                entity.Property(e => e.Status)
                    .IsRequired()
                    .HasConversion<int>();

                entity.Property(e => e.Amount)
                    .IsRequired()
                    .HasPrecision(18, 2);

                entity.Property(e => e.Currency)
                    .IsRequired()
                    .HasMaxLength(3);

                entity.Property(e => e.Description)
                    .HasMaxLength(500);

                entity.Property(e => e.TransactionDate)
                    .IsRequired()
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Relations
                entity.HasOne(e => e.SourceAccount)
                    .WithMany()
                    .HasForeignKey(e => e.SourceAccountId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.DestinationAccount)
                    .WithMany()
                    .HasForeignKey(e => e.DestinationAccountId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Index pour les recherches
                entity.HasIndex(e => e.SourceAccountId);
                entity.HasIndex(e => e.DestinationAccountId);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.TransactionDate);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.Type);
            });
        }
    }
}
