using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace TicketBot.Testing
{
    /// <summary>
    /// Simple UDP server for testing the UDP client functionality
    /// Run this separately to test UDP communication
    /// </summary>
    public class UdpTestServer
    {
        private UdpClient? _udpServer;
        private IPEndPoint? _clientEndPoint;
        private bool _isRunning;

        public async Task StartAsync(int port = 8080)
        {
            try
            {
                _udpServer = new UdpClient(port);
                _clientEndPoint = new IPEndPoint(IPAddress.Any, port);
                _isRunning = true;

                Console.WriteLine($"UDP Test Server started on port {port}");
                Console.WriteLine("Waiting for client connections...");

                while (_isRunning)
                {
                    try
                    {
                        var result = await _udpServer.ReceiveAsync();
                        var receivedData = Encoding.UTF8.GetString(result.Buffer);
                        
                        Console.WriteLine($"Received from {result.RemoteEndPoint}: {receivedData}");

                        // Echo back with a response
                        var response = await ProcessCommandAsync(receivedData);
                        var responseBytes = Encoding.UTF8.GetBytes(response);
                        
                        await _udpServer.SendAsync(responseBytes, responseBytes.Length, result.RemoteEndPoint);
                        Console.WriteLine($"Sent response: {response}");
                    }
                    catch (ObjectDisposedException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Server error: {ex.Message}");
            }
        }

        private async Task<string> ProcessCommandAsync(string command)
        {
            if (command.StartsWith("ACQUIRE_TICKET:"))
            {
                // Simulate ticket acquisition
                Console.WriteLine("Processing ticket acquisition...");
                await Task.Delay(100); // Simulate processing time
                return "TICKET_ACQUIRED:SUCCESS";
            }
            else if (command.StartsWith("GET_SEATS:"))
            {
                // Simulate seat data
                return "AVAILABLE_SEATS:358186619;358186620;358186621";
            }
            else if (command.StartsWith("SIGNALR:"))
            {
                Console.WriteLine($"SignalR forward: {command.Substring(8)}");
                return "ACK:SIGNALR_RECEIVED";
            }
            else
            {
                return $"ECHO:{command}";
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _udpServer?.Close();
            _udpServer?.Dispose();
            Console.WriteLine("UDP Test Server stopped");
        }
    }
}
