using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace TicketBot.Passo
{
    public class RawSignalRClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private string? _connectionToken;
        private string? _connectionId;

        public RawSignalRClient()
        {
            _httpClient = new HttpClient();
            _baseUrl = "https://signalrprod.passo.com.tr";
            
            // Set up headers to mimic a real browser
            _httpClient.DefaultRequestHeaders.Add("User-Agent", 
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json, text/plain, */*");
            _httpClient.DefaultRequestHeaders.Add("Accept-Language", "tr-TR,tr;q=0.9,en;q=0.8");
            _httpClient.DefaultRequestHeaders.Add("Cache-Control", "no-cache");
            _httpClient.DefaultRequestHeaders.Add("Pragma", "no-cache");
        }

        public async Task<bool> ConnectAsync()
        {
            try
            {
                Console.WriteLine("🔗 Connecting to Passo SignalR hub...");
                
                // Step 1: Negotiate connection
                var negotiateUrl = $"{_baseUrl}/signalr/negotiate?clientProtocol=1.2&connectionData=%5B%7B%22name%22%3A%22ticketinghub%22%7D%5D&_={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
                
                Console.WriteLine($"📋 Negotiating connection: {negotiateUrl}");
                var negotiateResponse = await _httpClient.GetAsync(negotiateUrl);
                var negotiateContent = await negotiateResponse.Content.ReadAsStringAsync();
                
                Console.WriteLine($"🔍 Negotiate response: {negotiateContent}");
                
                // Parse the negotiate response
                dynamic? negotiateResult = JsonConvert.DeserializeObject(negotiateContent);
                if (negotiateResult?.ConnectionToken != null)
                {
                    _connectionToken = negotiateResult.ConnectionToken;
                    _connectionId = negotiateResult.ConnectionId;
                    Console.WriteLine($"✅ Connection negotiated successfully!");
                    Console.WriteLine($"📝 Connection Token: {_connectionToken}");
                    Console.WriteLine($"🆔 Connection ID: {_connectionId}");
                    return true;
                }
                else
                {
                    Console.WriteLine("❌ Failed to negotiate connection - no token received");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Connection failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SendAsync(string method, object data)
        {
            try
            {
                if (string.IsNullOrEmpty(_connectionToken))
                {
                    Console.WriteLine("❌ Not connected - call ConnectAsync first");
                    return false;
                }

                Console.WriteLine($"📤 Sending method '{method}' to SignalR hub...");
                
                // Prepare the send request
                var sendUrl = $"{_baseUrl}/signalr/send?transport=longPolling&connectionToken={Uri.EscapeDataString(_connectionToken)}&connectionData=%5B%7B%22name%22%3A%22ticketinghub%22%7D%5D&_={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
                
                // Create the message data
                var messageData = new
                {
                    H = "ticketinghub",
                    M = method,
                    A = new object[] { data }
                };
                
                var jsonData = JsonConvert.SerializeObject(messageData);
                Console.WriteLine($"📋 Message data: {jsonData}");
                
                // Send the data
                var content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("data", jsonData)
                });
                
                var response = await _httpClient.PostAsync(sendUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                Console.WriteLine($"📨 Send response: {responseContent}");
                Console.WriteLine($"✅ Message sent successfully!");
                
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Send failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> AddToCartAsync(int eventId, int priceTypeId, int quantity = 1)
        {
            var cartData = new
            {
                EventId = eventId,
                PriceTypeId = priceTypeId,
                Quantity = quantity,
                SelectedDate = DateTime.Now.ToString("yyyy-MM-dd"),
                UserId = "guest_user",
                SessionId = Guid.NewGuid().ToString()
            };

            Console.WriteLine($"🛒 Adding to cart: Event {eventId}, PriceType {priceTypeId}, Qty {quantity}");
            return await SendAsync("AddToCart", cartData);
        }

        public async Task<bool> SendCartOperationAsync(string operation, object data)
        {
            Console.WriteLine($"🛒 Sending cart operation: {operation}");
            return await SendAsync(operation, data);
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }
}