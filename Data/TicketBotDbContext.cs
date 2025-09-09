using Microsoft.EntityFrameworkCore;
using TicketBot.Models;

namespace TicketBot.Data
{
    public class TicketBotDbContext : DbContext
    {
        public TicketBotDbContext(DbContextOptions<TicketBotDbContext> options) : base(options)
        {
        }

        // DbSets
        public DbSet<User> Users { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<BotAttempt> BotAttempts { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Event entity
            modelBuilder.Entity<Event>(entity =>
            {
                entity.HasKey(e => e.EventId);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.Venue).HasMaxLength(200);
                entity.Property(e => e.City).HasMaxLength(100);
                entity.Property(e => e.MinPrice).HasColumnType("decimal(10,2)");
                entity.Property(e => e.MaxPrice).HasColumnType("decimal(10,2)");
                entity.HasIndex(e => e.EventDate);
                entity.HasIndex(e => e.IsActive);
            });

            // Configure User entity
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(u => u.UserId);
                entity.Property(u => u.Username).IsRequired().HasMaxLength(100);
                entity.Property(u => u.Email).IsRequired().HasMaxLength(200);
                entity.Property(u => u.FirstName).HasMaxLength(100);
                entity.Property(u => u.LastName).HasMaxLength(100);
                entity.Property(u => u.Phone).HasMaxLength(20);
                entity.Property(u => u.BotSettings).HasMaxLength(500);
                entity.HasIndex(u => u.Username).IsUnique();
                entity.HasIndex(u => u.Email).IsUnique();
                entity.HasIndex(u => u.IsActive);
            });

            // Configure Ticket entity
            modelBuilder.Entity<Ticket>(entity =>
            {
                entity.HasKey(t => t.TicketId);
                entity.Property(t => t.SeatNumber).HasMaxLength(50);
                entity.Property(t => t.BlockName).HasMaxLength(100);
                entity.Property(t => t.Price).HasColumnType("decimal(10,2)");
                entity.Property(t => t.Status).IsRequired().HasMaxLength(50);
                
                entity.HasOne(t => t.Event)
                    .WithMany(e => e.Tickets)
                    .HasForeignKey(t => t.EventId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(t => new { t.EventId, t.SeatId, t.BlockId }).IsUnique();
                entity.HasIndex(t => t.Status);
                entity.HasIndex(t => t.UserId);
            });

            // Configure CartItem entity
            modelBuilder.Entity<CartItem>(entity =>
            {
                entity.HasKey(c => c.CartItemId);
                entity.Property(c => c.Price).HasColumnType("decimal(10,2)");
                entity.Property(c => c.Status).IsRequired().HasMaxLength(50);
                entity.Property(c => c.Notes).HasMaxLength(200);
                entity.Property(c => c.SignalRConnectionId).HasMaxLength(100);
                entity.Property(c => c.SignalRMethod).HasMaxLength(50);

                entity.HasOne(c => c.User)
                    .WithMany(u => u.CartItems)
                    .HasForeignKey(c => c.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(c => c.Event)
                    .WithMany(e => e.CartItems)
                    .HasForeignKey(c => c.EventId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Ticket)
                    .WithMany(t => t.CartItems)
                    .HasForeignKey(c => c.TicketId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => new { c.UserId, c.Status });
                entity.HasIndex(c => c.AddedAt);
                entity.HasIndex(c => c.ExpiresAt);
            });

            // Configure BotAttempt entity
            modelBuilder.Entity<BotAttempt>(entity =>
            {
                entity.HasKey(b => b.BotAttemptId);
                entity.Property(b => b.AttemptType).IsRequired().HasMaxLength(50);
                entity.Property(b => b.Method).IsRequired().HasMaxLength(100);
                entity.Property(b => b.Status).IsRequired().HasMaxLength(50);
                entity.Property(b => b.RequestData).HasMaxLength(1000);
                entity.Property(b => b.ResponseData).HasMaxLength(2000);
                entity.Property(b => b.ErrorMessage).HasMaxLength(500);
                entity.Property(b => b.SignalRConnectionId).HasMaxLength(100);
                entity.Property(b => b.UdpEndpoint).HasMaxLength(100);
                entity.Property(b => b.HttpEndpoint).HasMaxLength(200);

                entity.HasOne(b => b.User)
                    .WithMany(u => u.BotAttempts)
                    .HasForeignKey(b => b.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(b => b.Event)
                    .WithMany(e => e.BotAttempts)
                    .HasForeignKey(b => b.EventId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.Ticket)
                    .WithMany(t => t.BotAttempts)
                    .HasForeignKey(b => b.TicketId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(b => new { b.UserId, b.AttemptedAt });
                entity.HasIndex(b => new { b.EventId, b.AttemptedAt });
                entity.HasIndex(b => b.Status);
                entity.HasIndex(b => b.AttemptType);
                entity.HasIndex(b => b.WasSuccessful);
            });

            // Seed data
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            // Seed test user
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    UserId = 110302073L, // Using the same user ID from our tests
                    Username = "testuser",
                    Email = "test@example.com",
                    FirstName = "Test",
                    LastName = "User",
                    BotEnabled = true,
                    CreatedAt = DateTime.UtcNow,
                    LastLoginAt = DateTime.UtcNow
                }
            );

            // Seed test event
            modelBuilder.Entity<Event>().HasData(
                new Event
                {
                    EventId = 7974335L, // Using the same event ID from our tests
                    Title = "Test Concert Event",
                    Description = "A test concert for bot testing",
                    EventDate = DateTime.UtcNow.AddDays(30),
                    Venue = "Test Arena",
                    City = "Istanbul",
                    MinPrice = 100.00m,
                    MaxPrice = 500.00m,
                    TotalSeats = 10000,
                    AvailableSeats = 9500,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            );

            // Seed test tickets
            modelBuilder.Entity<Ticket>().HasData(
                new Ticket
                {
                    TicketId = 1L,
                    EventId = 7974335L,
                    SeatId = 358186619L, // Using the same seat ID from our tests
                    BlockId = 2764359L,  // Using the same block ID from our tests
                    SeatNumber = "A15",
                    BlockName = "VIP Section",
                    Price = 250.00m,
                    Status = "Available",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Ticket
                {
                    TicketId = 2L,
                    EventId = 7974335L,
                    SeatId = 358186620L,
                    BlockId = 2764359L,
                    SeatNumber = "A16",
                    BlockName = "VIP Section",
                    Price = 250.00m,
                    Status = "Available",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            );
        }
    }
}
