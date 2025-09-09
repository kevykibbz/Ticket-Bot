using Microsoft.AspNet.SignalR.Client;
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace TicketBot.Passo
{
    public class PassoTicketBot : IDisposable
    {
        private readonly HttpClient _httpClient;
        private HubConnection? _signalRConnection;
        private readonly string _baseUrl = "https://api.passo.com.tr/apigateway";
        private readonly string _signalRUrl = "https://signalrprod.passo.com.tr/signalr"; 

        public event EventHandler<TicketUpdateEventArgs>? TicketUpdated;
        public event EventHandler<string>? SignalRMessageReceived;

        public PassoTicketBot()
        {
            _httpClient = new HttpClient();
            SetupHttpHeaders();
        }

        private void SetupHttpHeaders()
        {
            _httpClient.DefaultRequestHeaders.Add("User-Agent", 
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json, text/plain, */*");
            _httpClient.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9");
        }

        public async Task InitializeSignalRAsync()
        {
            try
            {
                _signalRConnection = new HubConnection(_signalRUrl);
                
                // Create hub proxy
                var hubProxy = _signalRConnection.CreateHubProxy("ticketingHub");

                // Listen for ticket updates using old SignalR API
                hubProxy.On<string>("TicketUpdate", (message) =>
                {
                    SignalRMessageReceived?.Invoke(this, message);
                    Console.WriteLine($"SignalR Ticket Update: {message}");
                });

                // Listen for cart updates
                hubProxy.On<string>("CartUpdate", (message) =>
                {
                    SignalRMessageReceived?.Invoke(this, message);
                    Console.WriteLine($"SignalR Cart Update: {message}");
                });

                await _signalRConnection.Start();
                Console.WriteLine("SignalR connection established");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SignalR connection failed: {ex.Message}");
                throw;
            }
        }

        public async Task<SeatStatusResponse> GetSeatStatusAsync(long eventId, long blockId, long seatCategoryId, long? serieId = null)
        {
            try
            {
                var url = $"{_baseUrl}/product/api/v1/ticket/get-seat-status?eventId={eventId}&blockId={blockId}&seatCategoryId={seatCategoryId}";
                if (serieId.HasValue)
                    url += $"&serieId={serieId}";

                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var jsonContent = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<SeatStatusResponse>(jsonContent) ?? new SeatStatusResponse();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting seat status: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> AddSeatToBasketAsync(AddSeatRequest request)
        {
            try
            {
                var url = $"{_baseUrl}/basket/api/v1/ticketbasket/add-seat-to-basket";
                var jsonContent = JsonSerializer.Serialize(request);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(url, content);
                
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Successfully added seat {request.SeatId} to basket");
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Failed to add seat to basket: {response.StatusCode} - {errorContent}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding seat to basket: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> RemoveSeatFromBasketAsync(RemoveSeatRequest request)
        {
            try
            {
                var url = $"{_baseUrl}/basket/api/v1/ticketbasket/remove-seat-to-basket";
                var jsonContent = JsonSerializer.Serialize(request);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(url, content);
                
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Successfully removed seat {request.SeatId} from basket");
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Failed to remove seat from basket: {response.StatusCode} - {errorContent}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing seat from basket: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> ClearBasketAsync(string userId)
        {
            try
            {
                var url = $"{_baseUrl}/basket/api/v1/ticketbasket/remove-all-seat-from-booking-basket";
                var request = new { UserId = userId };
                var jsonContent = JsonSerializer.Serialize(request);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(url, content);
                
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Successfully cleared basket");
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Failed to clear basket: {response.StatusCode} - {errorContent}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error clearing basket: {ex.Message}");
                return false;
            }
        }

        // High-speed ticket acquisition method
        public async Task<bool> FastTicketAcquisitionAsync(TicketAcquisitionRequest request)
        {
            try
            {
                Console.WriteLine("Starting fast ticket acquisition...");

                // Step 1: Clear our own basket first
                await ClearBasketAsync(request.UserId.ToString());

                // Step 2: Remove seat from other's basket (if needed)
                if (request.RemoveFromOthersCart)
                {
                    var removeSeatRequest = new RemoveSeatRequest
                    {
                        BlockId = request.BlockId,
                        CartId = "00000000-0000-0000-0000-000000000000", // Default empty cart ID
                        EventId = request.EventId,
                        SeriesId = request.SeriesId,
                        SeatCategoryId = request.SeatCategoryId,
                        SeatCategoryTicketTypeId = request.SeatCategoryTicketTypeId,
                        SeatCategoryVariantId = request.SeatCategoryVariantId,
                        SeatId = request.SeatId,
                        UserId = request.UserId,
                        ChannelGroupId = request.ChannelGroupId,
                        SeatClassId = request.SeatClassId,
                        DiscountIntegrationId = 0
                    };

                    await RemoveSeatFromBasketAsync(removeSeatRequest);
                    await Task.Delay(100); // Small delay to ensure removal is processed
                }

                // Step 3: Add seat to our basket
                var addSeatRequest = new AddSeatRequest
                {
                    BlockId = request.BlockId,
                    EventId = request.EventId,
                    SeriesId = request.SeriesId,
                    SeatCategoryId = request.SeatCategoryId,
                    SeatCategoryTicketTypeId = request.SeatCategoryTicketTypeId,
                    SeatCategoryVariantId = request.SeatCategoryVariantId,
                    SeatId = request.SeatId,
                    UserId = request.UserId,
                    ChannelGroupId = request.ChannelGroupId,
                    SeatClassId = request.SeatClassId,
                    DiscountIntegrationId = 0
                };

                return await AddSeatToBasketAsync(addSeatRequest);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in fast ticket acquisition: {ex.Message}");
                return false;
            }
        }

        public void Dispose()
        {
            _signalRConnection?.Stop();
            _signalRConnection?.Dispose();
            _httpClient?.Dispose();
        }
    }

    // Data models
    public class AddSeatRequest
    {
        public long BlockId { get; set; }
        public long EventId { get; set; }
        public long? SeriesId { get; set; }
        public long SeatCategoryId { get; set; }
        public long SeatCategoryTicketTypeId { get; set; }
        public long SeatCategoryVariantId { get; set; }
        public long SeatId { get; set; }
        public long UserId { get; set; }
        public long ChannelGroupId { get; set; }
        public long SeatClassId { get; set; }
        public long DiscountIntegrationId { get; set; }
    }

    public class RemoveSeatRequest
    {
        public long BlockId { get; set; }
        public string CartId { get; set; } = string.Empty;
        public long EventId { get; set; }
        public long? SeriesId { get; set; }
        public long SeatCategoryId { get; set; }
        public long SeatCategoryTicketTypeId { get; set; }
        public long SeatCategoryVariantId { get; set; }
        public long SeatId { get; set; }
        public long UserId { get; set; }
        public long ChannelGroupId { get; set; }
        public long SeatClassId { get; set; }
        public long DiscountIntegrationId { get; set; }
    }

    public class TicketAcquisitionRequest
    {
        public long BlockId { get; set; }
        public long EventId { get; set; }
        public long? SeriesId { get; set; }
        public long SeatCategoryId { get; set; }
        public long SeatCategoryTicketTypeId { get; set; }
        public long SeatCategoryVariantId { get; set; }
        public long SeatId { get; set; }
        public long UserId { get; set; }
        public long ChannelGroupId { get; set; }
        public long SeatClassId { get; set; }
        public bool RemoveFromOthersCart { get; set; }
    }

    public class SeatStatusResponse
    {
        public List<Seat> Seats { get; set; } = new List<Seat>();
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class Seat
    {
        public long SeatId { get; set; }
        public string SeatName { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
        public decimal Price { get; set; }
    }

    public class TicketUpdateEventArgs : EventArgs
    {
        public long EventId { get; set; }
        public long SeatId { get; set; }
        public bool IsAvailable { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
