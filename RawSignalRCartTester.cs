using System;
using System.Threading.Tasks;

namespace TicketBot.Passo
{
    /// <summary>
    /// Tests cart operations using the raw SignalR client
    /// This is the implementation the user specifically requested for cart hijacking
    /// </summary>
    public class RawSignalRCartTester
    {
        public static async Task RunAsync()
        {
            Console.WriteLine("=== Raw SignalR Cart Operation Tester ===");
            Console.WriteLine("This uses direct HTTP requests to the SignalR endpoints");
            
            var client = new RawSignalRClient();
            
            try
            {
                Console.WriteLine("\nConnecting to SignalR using raw HTTP requests...");
                
                var connected = await client.ConnectAsync();
                
                if (!connected)
                {
                    Console.WriteLine("❌ Failed to connect using raw client");
                    return;
                }
                
                Console.WriteLine("\n=== TESTING CART OPERATIONS ===");
                
                // Test data from the instructions
                var testData = new
                {
                    BlockId = 2764359,
                    CartId = "00000000-0000-0000-0000-000000000000",
                    EventId = 7974335,
                    SeriesId = (object?)null,
                    SeatCategoryId = 9159487,
                    SeatCategoryTicketTypeId = 100,
                    SeatCategoryVariantId = 6604294,
                    SeatId = 358186619,
                    UserId = 110302073,
                    ChannelGroupId = 34657,
                    SeatClassId = 117,
                    DiscountIntegrationId = 0
                };
                
                // Test 1: Try to add ticket to cart via SignalR
                Console.WriteLine("\n1. Testing AddToCart via SignalR...");
                var addResult = await client.SendAsync("AddToCart", testData);
                Console.WriteLine($"AddToCart result: {addResult}");
                
                // Test 2: Try different method names that might exist
                var methodsToTry = new[]
                {
                    "addSeatToBasket",
                    "AddSeatToBasket", 
                    "addToCart",
                    "AddTicketToCart",
                    "RemoveSeatFromBasket",
                    "UpdateCart",
                    "CartUpdate",
                    "TicketOperation",
                    "BasketOperation"
                };
                
                Console.WriteLine("\n2. Testing various hub methods...");
                foreach (var method in methodsToTry)
                {
                    Console.WriteLine($"\nTrying method: {method}");
                    var result = await client.SendAsync(method, testData);
                    Console.WriteLine($"Result: {result}");
                    
                    // Small delay between attempts
                    await Task.Delay(500);
                }
                
                // Test 3: Try with simpler parameters
                Console.WriteLine("\n3. Testing with simpler parameters...");
                await client.SendAsync("JoinGroup", "cart_" + testData.UserId);
                await client.SendAsync("Subscribe", "cart_events");
                await client.SendAsync("GetCartStatus", testData.UserId);
                
                Console.WriteLine("\n✅ Raw SignalR testing completed!");
                Console.WriteLine("Check the debug output above to see which methods worked.");
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Raw SignalR test failed: {ex.Message}");
            }
            finally
            {
                client.Dispose();
                Console.WriteLine("Raw SignalR client disposed.");
            }
        }
    }
}