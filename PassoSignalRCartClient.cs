using Microsoft.AspNet.SignalR.Client;
using System;
using System.Threading.Tasks;
using System.Text.Json;
using System.Net.Http;
using System.Collections.Generic;
using System.Threading;
using System.Linq;

namespace TicketBot.Passo
{
    /// <summary>
    /// HTTP message handler that logs all requests and responses for debugging SignalR negotiation
    /// </summary>
    public class LoggingHttpMessageHandler : DelegatingHandler
    {
        private readonly EventHandler<string>? _debugMessage;

        public LoggingHttpMessageHandler(HttpMessageHandler innerHandler, EventHandler<string>? debugMessage) 
            : base(innerHandler)
        {
            _debugMessage = debugMessage;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Log the outgoing request
            _debugMessage?.Invoke(this, $"=== HTTP REQUEST ===");
            _debugMessage?.Invoke(this, $"Method: {request.Method}");
            _debugMessage?.Invoke(this, $"URL: {request.RequestUri}");
            _debugMessage?.Invoke(this, $"Headers: {string.Join(", ", request.Headers.Select(h => $"{h.Key}={string.Join(",", h.Value)}"))}");
            
            if (request.Content != null)
            {
                var content = await request.Content.ReadAsStringAsync();
                _debugMessage?.Invoke(this, $"Content: {content}");
            }
            
            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                
                _debugMessage?.Invoke(this, $"=== HTTP RESPONSE ===");
                _debugMessage?.Invoke(this, $"Status: {response.StatusCode} {response.ReasonPhrase}");
                _debugMessage?.Invoke(this, $"Headers: {string.Join(", ", response.Headers.Select(h => $"{h.Key}={string.Join(",", h.Value)}"))}");
                
                if (response.Content != null)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    _debugMessage?.Invoke(this, $"Response Body Length: {responseBody.Length}");
                    
                    if (responseBody.TrimStart().StartsWith("<"))
                    {
                        _debugMessage?.Invoke(this, "⚠️ HTML RESPONSE DETECTED:");
                        _debugMessage?.Invoke(this, responseBody.Length > 500 ? responseBody.Substring(0, 500) + "..." : responseBody);
                    }
                    else if (responseBody.TrimStart().StartsWith("{") || responseBody.TrimStart().StartsWith("["))
                    {
                        _debugMessage?.Invoke(this, "✅ JSON RESPONSE:");
                        _debugMessage?.Invoke(this, responseBody);
                    }
                    else
                    {
                        _debugMessage?.Invoke(this, "❓ UNKNOWN RESPONSE:");
                        _debugMessage?.Invoke(this, responseBody.Length > 200 ? responseBody.Substring(0, 200) + "..." : responseBody);
                    }
                    
                    // Create new content for the response since we consumed it
                    response.Content = new StringContent(responseBody, System.Text.Encoding.UTF8, response.Content.Headers.ContentType?.MediaType ?? "application/json");
                }
                
                return response;
            }
            catch (Exception ex)
            {
                _debugMessage?.Invoke(this, $"=== HTTP REQUEST FAILED ===");
                _debugMessage?.Invoke(this, $"Exception: {ex.Message}");
                _debugMessage?.Invoke(this, $"Exception Type: {ex.GetType().Name}");
                throw;
            }
        }
    }

    /// <summary>
    /// Advanced SignalR client for old ASP.NET SignalR - specifically designed for cart operations on passo.com.tr
    /// </summary>
    public class PassoSignalRCartClient : IDisposable
    {
        private HubConnection? _connection;
        private IHubProxy? _hubProxy;
        private bool _isConnected = false;
        private readonly string _hubUrl;

        public event EventHandler<string>? DebugMessage;

        public PassoSignalRCartClient(string hubUrl)
        {
            _hubUrl = hubUrl;
        }

        public async Task<bool> ConnectAsync()
        {
            // Based on our testing, we know this endpoint works for negotiation
            var workingUrl = "https://signalrprod.passo.com.tr";
            
            DebugMessage?.Invoke(this, $"=== CONNECTING TO WORKING ENDPOINT: {workingUrl} ===");
            
            try
            {
                // Create connection for old SignalR using the working base URL
                _connection = new HubConnection(workingUrl);
                
                DebugMessage?.Invoke(this, $"Created connection to: {workingUrl}");
                
                // Add realistic browser headers including cookies that might be needed
                _connection.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                _connection.Headers.Add("Accept", "*/*");
                _connection.Headers.Add("Accept-Language", "tr-TR,tr;q=0.9,en;q=0.8");
                _connection.Headers.Add("Origin", "https://www.passo.com.tr");
                _connection.Headers.Add("Referer", "https://www.passo.com.tr/");
                _connection.Headers.Add("X-Requested-With", "XMLHttpRequest");
                
                // Try to get session cookies by visiting the main site first
                await GetSessionCookies();
                
                DebugMessage?.Invoke(this, "Headers and session configured. Creating hub proxy...");
                
                // Based on our earlier successful discovery, let's try different hub names
                var hubNames = new[] { "ticketingHub", "chatHub", "eventHub", "cartHub", "passoHub" };
                
                IHubProxy? workingProxy = null;
                string? workingHubName = null;
                
                foreach (var hubName in hubNames)
                {
                    try
                    {
                        var testProxy = _connection.CreateHubProxy(hubName);
                        DebugMessage?.Invoke(this, $"Created proxy for hub: {hubName}");
                        
                        // Use the first hub for connection attempt
                        if (workingProxy == null)
                        {
                            workingProxy = testProxy;
                            workingHubName = hubName;
                            _hubProxy = testProxy;
                        }
                    }
                    catch (Exception ex)
                    {
                        DebugMessage?.Invoke(this, $"Failed to create proxy for hub '{hubName}': {ex.Message}");
                    }
                }
                
                if (_hubProxy == null)
                {
                    DebugMessage?.Invoke(this, "❌ Failed to create any hub proxy");
                    return false;
                }
                
                DebugMessage?.Invoke(this, $"Using hub: {workingHubName}");

                // Set up event handlers
                SetupHubListeners();
                SetupConnectionEvents();

                DebugMessage?.Invoke(this, "=== ATTEMPTING TO START CONNECTION ===");
                
                // First, let's manually check the negotiate endpoint to see what we get
                await TestNegotiateEndpoint(workingUrl);
                
                // Try with timeout
                var connectTask = _connection.Start();
                var timeoutTask = Task.Delay(8000);
                
                var completed = await Task.WhenAny(connectTask, timeoutTask);
                
                if (completed == timeoutTask)
                {
                    DebugMessage?.Invoke(this, $"❌ Connection to {workingUrl} timed out");
                    return false;
                }
                
                await connectTask; // Will throw if failed
                
                _isConnected = true;
                DebugMessage?.Invoke(this, "✅ CONNECTION SUCCESSFUL!");
                DebugMessage?.Invoke(this, $"Connected to: {workingUrl}");
                DebugMessage?.Invoke(this, $"Using hub: {workingHubName}");
                DebugMessage?.Invoke(this, $"Connection State: {_connection.State}");
                DebugMessage?.Invoke(this, $"Connection ID: {_connection.ConnectionId}");
                
                // Wait for any welcome messages
                DebugMessage?.Invoke(this, "=== WAITING FOR WELCOME MESSAGES ===");
                await Task.Delay(2000);
                
                // Test basic functionality with different hub names
                await TestBasicMethods();
                
                return true;
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke(this, $"❌ Failed to connect to {workingUrl}");
                DebugMessage?.Invoke(this, $"Error: {ex.Message}");
                DebugMessage?.Invoke(this, $"Error Type: {ex.GetType().Name}");
                
                // Log full exception details to see what the server returned
                DebugMessage?.Invoke(this, $"=== FULL EXCEPTION DETAILS ===");
                DebugMessage?.Invoke(this, ex.ToString());
                
                if (ex.InnerException != null)
                {
                    DebugMessage?.Invoke(this, $"=== INNER EXCEPTION ===");
                    DebugMessage?.Invoke(this, ex.InnerException.ToString());
                }
                
                return false;
            }
        }

        private async Task TestNegotiateEndpoint(string baseUrl)
        {
            try
            {
                DebugMessage?.Invoke(this, "=== MANUAL NEGOTIATE ENDPOINT TEST ===");
                
                using var httpClient = new HttpClient();
                
                // Add the same headers we use for SignalR
                httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                httpClient.DefaultRequestHeaders.Add("Accept", "*/*");
                httpClient.DefaultRequestHeaders.Add("Accept-Language", "tr-TR,tr;q=0.9,en;q=0.8");
                httpClient.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
                
                // Try different negotiate URLs
                var negotiateUrls = new[]
                {
                    $"{baseUrl}/negotiate",
                    $"{baseUrl}/signalr/negotiate", 
                    $"{baseUrl}/negotiate?negotiateVersion=1",
                    $"{baseUrl}/signalr/negotiate?negotiateVersion=1"
                };
                
                foreach (var negotiateUrl in negotiateUrls)
                {
                    try
                    {
                        DebugMessage?.Invoke(this, $"Testing negotiate URL: {negotiateUrl}");
                        
                        var response = await httpClient.GetAsync(negotiateUrl);
                        DebugMessage?.Invoke(this, $"Status: {response.StatusCode} {response.ReasonPhrase}");
                        DebugMessage?.Invoke(this, $"Headers: {string.Join(", ", response.Headers.Select(h => $"{h.Key}={string.Join(",", h.Value)}"))}");
                        
                        var content = await response.Content.ReadAsStringAsync();
                        DebugMessage?.Invoke(this, $"Content Length: {content.Length}");
                        
                        if (content.TrimStart().StartsWith("<"))
                        {
                            DebugMessage?.Invoke(this, "🚨 HTML RESPONSE DETECTED:");
                            DebugMessage?.Invoke(this, content.Length > 800 ? content.Substring(0, 800) + "..." : content);
                        }
                        else if (content.TrimStart().StartsWith("{"))
                        {
                            DebugMessage?.Invoke(this, "✅ JSON RESPONSE DETECTED:");
                            DebugMessage?.Invoke(this, content);
                        }
                        else
                        {
                            DebugMessage?.Invoke(this, "❓ UNKNOWN RESPONSE FORMAT:");
                            DebugMessage?.Invoke(this, content.Length > 300 ? content.Substring(0, 300) + "..." : content);
                        }
                        
                        if (response.IsSuccessStatusCode)
                        {
                            DebugMessage?.Invoke(this, "✅ This negotiate endpoint works!");
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        DebugMessage?.Invoke(this, $"❌ Failed to test {negotiateUrl}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke(this, $"❌ Error testing negotiate endpoints: {ex.Message}");
            }
        }

        private async Task GetSessionCookies()
        {
            try
            {
                DebugMessage?.Invoke(this, "=== GETTING SESSION COOKIES ===");
                
                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                
                // Visit the main site to get session cookies
                var response = await httpClient.GetAsync("https://www.passo.com.tr/");
                DebugMessage?.Invoke(this, $"Main site response: {response.StatusCode}");
                
                // Extract cookies if any
                if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
                {
                    DebugMessage?.Invoke(this, $"Found cookies: {string.Join("; ", cookies)}");
                    
                    // Add cookies to SignalR connection
                    foreach (var cookie in cookies)
                    {
                        if (!string.IsNullOrEmpty(cookie))
                        {
                            _connection?.Headers.Add("Cookie", cookie.Split(';')[0]);
                        }
                    }
                }
                else
                {
                    DebugMessage?.Invoke(this, "No cookies found in main site response");
                }
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke(this, $"❌ Error getting session cookies: {ex.Message}");
            }
        }

        private void SetupConnectionEvents()
        {
            if (_connection == null) return;

            // Set up connection events  
            _connection.StateChanged += (change) =>
            {
                DebugMessage?.Invoke(this, $"=== CONNECTION STATE CHANGED ===");
                DebugMessage?.Invoke(this, $"Old State: {change.OldState}");
                DebugMessage?.Invoke(this, $"New State: {change.NewState}");
            };

            _connection.Received += (data) =>
            {
                DebugMessage?.Invoke(this, $"=== RAW DATA RECEIVED ===");
                DebugMessage?.Invoke(this, $"Data Type: {data?.GetType()?.Name}");
                DebugMessage?.Invoke(this, $"Data Length: {data?.ToString()?.Length}");
                DebugMessage?.Invoke(this, $"Raw Data: {data}");
                
                // Try to detect if it's HTML
                var dataStr = data?.ToString();
                if (!string.IsNullOrEmpty(dataStr))
                {
                    if (dataStr.TrimStart().StartsWith("<"))
                    {
                        DebugMessage?.Invoke(this, "⚠️ DETECTED HTML RESPONSE:");
                        DebugMessage?.Invoke(this, dataStr.Length > 500 ? dataStr.Substring(0, 500) + "..." : dataStr);
                    }
                    else if (dataStr.TrimStart().StartsWith("{") || dataStr.TrimStart().StartsWith("["))
                    {
                        DebugMessage?.Invoke(this, "✅ DETECTED JSON RESPONSE:");
                        DebugMessage?.Invoke(this, dataStr);
                    }
                    else
                    {
                        DebugMessage?.Invoke(this, "❓ UNKNOWN RESPONSE FORMAT:");
                        DebugMessage?.Invoke(this, dataStr.Length > 200 ? dataStr.Substring(0, 200) + "..." : dataStr);
                    }
                }
            };

            _connection.Error += (error) =>
            {
                DebugMessage?.Invoke(this, $"=== CONNECTION ERROR ===");
                DebugMessage?.Invoke(this, $"Error: {error.Message}");
                DebugMessage?.Invoke(this, $"Error Type: {error.GetType().Name}");
                if (error.InnerException != null)
                {
                    DebugMessage?.Invoke(this, $"Inner Error: {error.InnerException.Message}");
                    DebugMessage?.Invoke(this, $"Inner Error Type: {error.InnerException.GetType().Name}");
                }
                
                // Log full exception details for debugging
                DebugMessage?.Invoke(this, $"Full Exception: {error}");
            };

            _connection.Closed += () =>
            {
                DebugMessage?.Invoke(this, $"=== CONNECTION CLOSED ===");
                _isConnected = false;
            };

            _connection.Reconnecting += () =>
            {
                DebugMessage?.Invoke(this, $"=== CONNECTION RECONNECTING ===");
            };

            _connection.Reconnected += () =>
            {
                DebugMessage?.Invoke(this, $"=== CONNECTION RECONNECTED ===");
            };

            // Add logging for connection slow events
            _connection.ConnectionSlow += () =>
            {
                DebugMessage?.Invoke(this, $"=== CONNECTION SLOW ===");
            };
        }

        private void SetupHubListeners()
        {
            if (_hubProxy == null) return;

            DebugMessage?.Invoke(this, "Setting up hub method listeners...");

            // Listen for all possible methods
            var methodsToListen = new[]
            {
                "AddToGroup", "RemoveToGroup", "ReceiveMessage", "TicketStatusUpdate",
                "CartUpdate", "SeatUpdate", "TicketAdded", "TicketRemoved", "Welcome",
                "UserConnected", "GroupJoined", "Notification", "Update", "Broadcast"
            };

            foreach (var method in methodsToListen)
            {
                _hubProxy.On<object>(method, (data) =>
                {
                    DebugMessage?.Invoke(this, $"=== RECEIVED HUB METHOD: {method} ===");
                    DebugMessage?.Invoke(this, $"Data: {JsonSerializer.Serialize(data)}");
                    DebugMessage?.Invoke(this, $"Data Type: {data?.GetType().Name ?? "null"}");
                });

                // Also listen with no parameters
                _hubProxy.On(method, () =>
                {
                    DebugMessage?.Invoke(this, $"=== RECEIVED HUB METHOD (no params): {method} ===");
                });
            }

            DebugMessage?.Invoke(this, "Hub listeners configured");
        }

        private async Task TestBasicMethods()
        {
            if (_hubProxy == null || !_isConnected)
            {
                DebugMessage?.Invoke(this, "Cannot test methods - not connected");
                return;
            }

            DebugMessage?.Invoke(this, "=== TESTING BASIC HUB METHODS ===");

            // Try very basic methods that might exist
            var basicMethods = new[] { "join", "leave", "hello", "test", "echo", "status" };
            
            foreach (var method in basicMethods)
            {
                try
                {
                    DebugMessage?.Invoke(this, $"Trying basic method: {method}");
                    
                    // Try without parameters first
                    var result = await _hubProxy.Invoke<object>(method);
                    DebugMessage?.Invoke(this, $"✅ {method} succeeded: {JsonSerializer.Serialize(result)}");
                    break; // Found a working method, stop testing
                }
                catch (Exception ex)
                {
                    DebugMessage?.Invoke(this, $"❌ {method} failed: {ex.Message}");
                }
            }

            // Try the methods we found in the original discovery
            var discoveredMethods = new[] { "AddToGroup", "RemoveToGroup" };
            
            foreach (var method in discoveredMethods)
            {
                try
                {
                    DebugMessage?.Invoke(this, $"Trying discovered method: {method}");
                    
                    // Try with minimal parameters
                    if (method == "AddToGroup")
                    {
                        var result = await _hubProxy.Invoke<object>(method, "test", "testuser");
                        DebugMessage?.Invoke(this, $"✅ {method} succeeded: {JsonSerializer.Serialize(result)}");
                    }
                    else if (method == "RemoveToGroup")
                    {
                        var result = await _hubProxy.Invoke<object>(method, "test", "testuser");
                        DebugMessage?.Invoke(this, $"✅ {method} succeeded: {JsonSerializer.Serialize(result)}");
                    }
                }
                catch (Exception ex)
                {
                    DebugMessage?.Invoke(this, $"❌ {method} failed: {ex.Message}");
                    
                    // Try to get more details about the exception
                    if (ex.InnerException != null)
                    {
                        DebugMessage?.Invoke(this, $"   Inner Exception: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}");
                    }
                }
            }

            // Also try connection information
            DebugMessage?.Invoke(this, "=== CONNECTION INFORMATION ===");
            DebugMessage?.Invoke(this, $"Connection State: {_connection?.State}");
            DebugMessage?.Invoke(this, $"Connection ID: {_connection?.ConnectionId}");
            DebugMessage?.Invoke(this, $"Connection URL: {_connection?.Url}");
            
            // Try to send a simple message to see if the server responds
            try
            {
                DebugMessage?.Invoke(this, "=== TESTING SIMPLE MESSAGE SEND ===");
                var testResult = await _hubProxy.Invoke<object>("send", "Hello from C# client");
                DebugMessage?.Invoke(this, $"Send test result: {JsonSerializer.Serialize(testResult)}");
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke(this, $"Send test failed: {ex.Message}");
            }
        }

        public async Task<bool> TryAddTicketToCartAsync(string eventId, string seatId, string blockId, string userId)
        {
            try
            {
                if (_hubProxy == null || !_isConnected)
                {
                    DebugMessage?.Invoke(this, "Not connected to SignalR hub");
                    return false;
                }

                DebugMessage?.Invoke(this, "=== ATTEMPTING TO ADD TICKET TO CART VIA SIGNALR ===");
                DebugMessage?.Invoke(this, $"EventId: {eventId}, SeatId: {seatId}, BlockId: {blockId}, UserId: {userId}");

                // Try different cart methods with various parameter formats
                var cartMethods = new[] { "AddToCart", "AddTicketToCart", "ReserveTicket", "SelectSeat" };

                foreach (var method in cartMethods)
                {
                    // Try with object parameter
                    try
                    {
                        var cartRequest = new
                        {
                            EventId = eventId,
                            SeatId = seatId,
                            BlockId = blockId,
                            UserId = userId
                        };

                        DebugMessage?.Invoke(this, $"Trying {method} with object parameter...");
                        var result = await _hubProxy.Invoke<object>(method, cartRequest);
                        DebugMessage?.Invoke(this, $"✅ SUCCESS WITH {method}: {JsonSerializer.Serialize(result)}");
                        return true;
                    }
                    catch (Exception ex)
                    {
                        DebugMessage?.Invoke(this, $"{method} (object) failed: {ex.Message}");
                    }

                    // Try with separate parameters
                    try
                    {
                        DebugMessage?.Invoke(this, $"Trying {method} with separate parameters...");
                        var result = await _hubProxy.Invoke<object>(method, eventId, seatId, blockId, userId);
                        DebugMessage?.Invoke(this, $"✅ SUCCESS WITH {method}: {JsonSerializer.Serialize(result)}");
                        return true;
                    }
                    catch (Exception ex)
                    {
                        DebugMessage?.Invoke(this, $"{method} (separate params) failed: {ex.Message}");
                    }
                }

                DebugMessage?.Invoke(this, "❌ All cart methods failed");
                return false;
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke(this, $"❌ ERROR IN CART OPERATION: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> TryJoinGroupAsync(string groupName, string userId)
        {
            try
            {
                if (_hubProxy == null || !_isConnected)
                {
                    DebugMessage?.Invoke(this, "Not connected to SignalR hub");
                    return false;
                }

                DebugMessage?.Invoke(this, $"=== ATTEMPTING TO JOIN GROUP: {groupName} ===");

                var result = await _hubProxy.Invoke<object>("AddToGroup", groupName, userId);
                DebugMessage?.Invoke(this, $"✅ JOIN GROUP SUCCESS: {JsonSerializer.Serialize(result)}");
                return true;
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke(this, $"❌ JOIN GROUP FAILED: {ex.Message}");
                return false;
            }
        }

        public bool IsConnected => _isConnected && _connection?.State == ConnectionState.Connected;

        public void Disconnect()
        {
            try
            {
                if (_connection != null)
                {
                    DebugMessage?.Invoke(this, "Disconnecting SignalR connection...");
                    _connection.Stop();
                    _connection.Dispose();
                }
                _isConnected = false;
            }
            catch (Exception ex)
            {
                DebugMessage?.Invoke(this, $"Error during disconnect: {ex.Message}");
            }
        }

        public void Dispose()
        {
            Disconnect();
        }
    }
}
