using System;
using System.Threading.Tasks;
using TicketBot.Passo;

namespace TicketBot
{
    /// <summary>
    /// Specialized program for testing SignalR cart operations on passo.com.tr
    /// This is exactly what you requested - code to add tickets to cart via SignalR
    /// </summary>
    public class SignalRCartTester
    {
        public static async Task RunAsync()
        {
            Console.WriteLine("=== Passo.com.tr SignalR Cart Operation Tester ===");
            Console.WriteLine("This program attempts to add tickets to cart via SignalR socket");
            Console.WriteLine();

            PassoSignalRCartClient? signalRClient = null;

            try
            {
                // Initialize SignalR client with hub URL
                signalRClient = new PassoSignalRCartClient("https://signalrprod.passo.com.tr/signalr");
                
                // Subscribe to events
                signalRClient.DebugMessage += (sender, message) =>
                {
                    Console.WriteLine($"[DEBUG] {message}");
                };

                Console.WriteLine("Connecting to SignalR hub...");
                var connected = await signalRClient.ConnectAsync();

                if (!connected)
                {
                    Console.WriteLine("Failed to connect to SignalR hub. Exiting...");
                    return;
                }

                Console.WriteLine("Connected successfully!");
                Console.WriteLine();

                // Your specific test values from instructions.txt
                var eventId = 7974335L;
                var blockId = 2764359L;
                var seatId = 358186619L;
                var userId = 110302073L;

                // Join event group for real-time updates
                Console.WriteLine("=== JOINING TICKETING GROUP ===");
                await signalRClient.TryJoinGroupAsync($"event_{eventId}", userId.ToString());
                Console.WriteLine();

                // Main operation: Try to add ticket to cart via SignalR
                Console.WriteLine("=== ATTEMPTING TO ADD TICKET TO CART VIA SIGNALR ===");
                Console.WriteLine($"Event ID: {eventId}");
                Console.WriteLine($"Seat ID: {seatId}");
                Console.WriteLine($"Block ID: {blockId}");
                Console.WriteLine($"User ID: {userId}");
                Console.WriteLine();

                var success = await signalRClient.TryAddTicketToCartAsync(eventId.ToString(), seatId.ToString(), blockId.ToString(), userId.ToString());

                if (success)
                {
                    Console.WriteLine("✅ SUCCESS: Ticket added to cart via SignalR!");
                }
                else
                {
                    Console.WriteLine("❌ FAILED: Could not add ticket via SignalR");
                    Console.WriteLine("This might mean:");
                    Console.WriteLine("1. The SignalR hub doesn't support cart operations");
                    Console.WriteLine("2. Authentication is required");
                    Console.WriteLine("3. Different method names are used");
                    Console.WriteLine("4. Different parameters are expected");
                }

                Console.WriteLine();
                Console.WriteLine("=== TESTING REMOVE OPERATION ===");
                Console.WriteLine("Remove operation not implemented yet - would need to test different SignalR methods");
                // TODO: Implement remove operation once we discover the correct hub methods
                // var removeSuccess = await signalRClient.TryRemoveTicketFromCartAsync(eventId.ToString(), seatId.ToString(), userId.ToString());
                
                // if (removeSuccess)
                // {
                //     Console.WriteLine("✅ SUCCESS: Ticket removed from cart via SignalR!");
                // }
                // else
                // {
                //     Console.WriteLine("❌ FAILED: Could not remove ticket via SignalR");
                // }

                Console.WriteLine();
                Console.WriteLine("=== REAL-TIME MONITORING ===");
                Console.WriteLine("Listening for real-time updates... Press any key to stop.");
                
                // Keep connection alive and listen for messages
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
            finally
            {
                signalRClient?.Dispose();
                Console.WriteLine("SignalR client disposed.");
            }
        }
    }
}
