using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TicketBot.Communication;
using TicketBot.Passo;
using TicketBot.Data;
using TicketBot.Testing;

namespace TicketBot
{
    class Program
    {
        private static IConfiguration? _configuration;
        private static IServiceProvider? _serviceProvider;

        static async Task Main(string[] args)
        {
            // Setup configuration
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            
            _configuration = builder.Build();

            // Setup dependency injection
            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            // Setup database
            await SetupDatabase();

            Console.WriteLine("=== Ticket Bot Suite ===");
            Console.WriteLine("Choose an option:");
            Console.WriteLine("1. Run SignalR Cart Tester (Test cart operations via SignalR)");
            Console.WriteLine("2. Run Full Bot (UDP + HTTP + SignalR)");
            Console.WriteLine("3. Run UDP Test Server");
            Console.WriteLine("4. Database Operations");
            Console.WriteLine("5. Run Raw SignalR Cart Tester (NEW - Direct HTTP approach)");
            Console.WriteLine("6. Exit");
            Console.Write("Enter your choice (1-6): ");

            var choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    await RunSignalRCartTester();
                    break;
                case "2":
                    await RunFullBot();
                    break;
                case "3":
                    await RunUdpTestServer();
                    break;
                case "4":
                    await RunDatabaseOperations();
                    break;
                case "5":
                    await RunRawSignalRCartTester();
                    break;
                case "6":
                    Console.WriteLine("Exiting...");
                    break;
                default:
                    Console.WriteLine("Invalid choice. Exiting...");
                    break;
            }

            // Cleanup
            if (_serviceProvider is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            // Add configuration
            services.AddSingleton(_configuration!);

            // Add logging
            services.AddLogging(builder =>
            {
                builder.AddConsole();
                builder.AddDebug();
            });

            // Add Entity Framework
            services.AddDbContext<TicketBotDbContext>(options =>
                options.UseSqlite(_configuration!.GetConnectionString("DefaultConnection")));

            // Add application services
            services.AddTransient<UdpSocketClient>();
            services.AddTransient<PassoSignalRCartClient>();
            services.AddTransient<TicketBot.Testing.UdpTestServer>();
        }

        private static async Task SetupDatabase()
        {
            using var scope = _serviceProvider!.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<TicketBotDbContext>();
            
            try
            {
                Console.WriteLine("Setting up database...");
                
                // Ensure database is created and migrations are applied
                await context.Database.EnsureCreatedAsync();
                
                Console.WriteLine("✅ Database setup completed successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Database setup failed: {ex.Message}");
                Console.WriteLine("Make sure SQL Server LocalDB is installed and running.");
            }
        }

        private static async Task RunDatabaseOperations()
        {
            using var scope = _serviceProvider!.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<TicketBotDbContext>();
            
            Console.WriteLine("\n=== Database Operations ===");
            Console.WriteLine("1. View Events");
            Console.WriteLine("2. View Users");
            Console.WriteLine("3. View Tickets");
            Console.WriteLine("4. View Cart Items");
            Console.WriteLine("5. View Bot Attempts");
            Console.WriteLine("6. Reset Database");
            Console.Write("Enter your choice (1-6): ");
            
            var choice = Console.ReadLine();
            
            switch (choice)
            {
                case "1":
                    await ShowEvents(context);
                    break;
                case "2":
                    await ShowUsers(context);
                    break;
                case "3":
                    await ShowTickets(context);
                    break;
                case "4":
                    await ShowCartItems(context);
                    break;
                case "5":
                    await ShowBotAttempts(context);
                    break;
                case "6":
                    await ResetDatabase(context);
                    break;
                default:
                    Console.WriteLine("Invalid choice");
                    break;
            }
        }

        private static async Task ShowEvents(TicketBotDbContext context)
        {
            var events = await context.Events.ToListAsync();
            Console.WriteLine($"\n=== Events ({events.Count}) ===");
            foreach (var evt in events)
            {
                Console.WriteLine($"ID: {evt.EventId}, Title: {evt.Title}, Date: {evt.EventDate:yyyy-MM-dd}, Active: {evt.IsActive}");
            }
        }

        private static async Task ShowUsers(TicketBotDbContext context)
        {
            var users = await context.Users.ToListAsync();
            Console.WriteLine($"\n=== Users ({users.Count}) ===");
            foreach (var user in users)
            {
                Console.WriteLine($"ID: {user.UserId}, Username: {user.Username}, Email: {user.Email}, Bot Enabled: {user.BotEnabled}");
            }
        }

        private static async Task ShowTickets(TicketBotDbContext context)
        {
            var tickets = await context.Tickets.Include(t => t.Event).ToListAsync();
            Console.WriteLine($"\n=== Tickets ({tickets.Count}) ===");
            foreach (var ticket in tickets)
            {
                Console.WriteLine($"ID: {ticket.TicketId}, Event: {ticket.Event.Title}, Seat: {ticket.SeatNumber}, Price: {ticket.Price:C}, Status: {ticket.Status}");
            }
        }

        private static async Task ShowCartItems(TicketBotDbContext context)
        {
            var cartItems = await context.CartItems
                .Include(c => c.User)
                .Include(c => c.Event)
                .Include(c => c.Ticket)
                .ToListAsync();
            
            Console.WriteLine($"\n=== Cart Items ({cartItems.Count}) ===");
            foreach (var item in cartItems)
            {
                Console.WriteLine($"ID: {item.CartItemId}, User: {item.User.Username}, Event: {item.Event.Title}, Status: {item.Status}, Added: {item.AddedAt:yyyy-MM-dd HH:mm}");
            }
        }

        private static async Task ShowBotAttempts(TicketBotDbContext context)
        {
            var attempts = await context.BotAttempts
                .Include(b => b.User)
                .Include(b => b.Event)
                .OrderByDescending(b => b.AttemptedAt)
                .Take(20)
                .ToListAsync();
            
            Console.WriteLine($"\n=== Recent Bot Attempts ({attempts.Count}) ===");
            foreach (var attempt in attempts)
            {
                Console.WriteLine($"ID: {attempt.BotAttemptId}, User: {attempt.User.Username}, Type: {attempt.AttemptType}, Method: {attempt.Method}, Status: {attempt.Status}, Time: {attempt.ResponseTimeMs}ms, At: {attempt.AttemptedAt:yyyy-MM-dd HH:mm:ss}");
            }
        }

        private static async Task ResetDatabase(TicketBotDbContext context)
        {
            Console.Write("Are you sure you want to reset the database? (y/N): ");
            var confirm = Console.ReadLine();
            
            if (confirm?.ToLower() == "y")
            {
                Console.WriteLine("Resetting database...");
                await context.Database.EnsureDeletedAsync();
                await context.Database.EnsureCreatedAsync();
                Console.WriteLine("✅ Database reset completed!");
            }
            else
            {
                Console.WriteLine("Database reset cancelled.");
            }
        }

        private static async Task RunSignalRCartTester()
        {
            Console.WriteLine("\n=== Starting SignalR Cart Tester ===");
            await SignalRCartTester.RunAsync();
        }

        private static async Task RunRawSignalRCartTester()
        {
            Console.WriteLine("\n=== Starting Raw SignalR Cart Tester ===");
            await RawSignalRCartTester.RunAsync();
        }

        private static async Task RunUdpTestServer()
        {
            Console.WriteLine("\n=== Starting UDP Test Server ===");
            using var scope = _serviceProvider!.CreateScope();
            var server = scope.ServiceProvider.GetRequiredService<TicketBot.Testing.UdpTestServer>();
            await server.StartAsync();
        }

        private static async Task RunFullBot()
        {
            Console.WriteLine("\n=== Starting Full Bot (UDP + HTTP + SignalR) ===");
            // This would integrate all components
            Console.WriteLine("Full bot integration not implemented yet.");
            await Task.Delay(1000);
        }
    }
}
