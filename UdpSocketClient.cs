using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Threading;

namespace TicketBot.Communication
{
    public class UdpSocketClient : IDisposable
    {
        private UdpClient? _udpClient;
        private IPEndPoint _remoteEndPoint;
        private bool _isListening;
        private CancellationTokenSource _cancellationTokenSource;

        public event EventHandler<string>? DataReceived;
        public event EventHandler<Exception>? ErrorOccurred;

        public UdpSocketClient(string serverIp, int serverPort)
        {
            _remoteEndPoint = new IPEndPoint(IPAddress.Parse(serverIp), serverPort);
            _cancellationTokenSource = new CancellationTokenSource();
        }

        public void Connect()
        {
            try
            {
                _udpClient = new UdpClient();
                // For UDP, we don't need to "connect" like TCP, just set the remote endpoint
                _udpClient.Connect(_remoteEndPoint); // This is optional for UDP
                Console.WriteLine($"UDP client initialized for {_remoteEndPoint}");
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, ex);
                throw;
            }
        }

        public async Task SendDataAsync(string data)
        {
            if (_udpClient == null)
                throw new InvalidOperationException("UDP client not connected. Call ConnectAsync() first.");

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(data);
                await _udpClient.SendAsync(bytes, bytes.Length, _remoteEndPoint);
                Console.WriteLine($"Sent data: {data}");
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, ex);
                throw;
            }
        }

        public async Task SendDataAsync(byte[] data)
        {
            if (_udpClient == null)
                throw new InvalidOperationException("UDP client not connected. Call ConnectAsync() first.");

            try
            {
                await _udpClient.SendAsync(data, data.Length, _remoteEndPoint);
                Console.WriteLine($"Sent {data.Length} bytes");
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, ex);
                throw;
            }
        }

        public async Task StartListeningAsync()
        {
            if (_udpClient == null)
                throw new InvalidOperationException("UDP client not connected. Call ConnectAsync() first.");

            _isListening = true;
            await Task.Run(async () =>
            {
                while (_isListening && !_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        var result = await _udpClient.ReceiveAsync();
                        string receivedData = Encoding.UTF8.GetString(result.Buffer);
                        DataReceived?.Invoke(this, receivedData);
                        Console.WriteLine($"Received data from {result.RemoteEndPoint}: {receivedData}");
                    }
                    catch (ObjectDisposedException)
                    {
                        // Client disposed, exit gracefully
                        break;
                    }
                    catch (Exception ex)
                    {
                        ErrorOccurred?.Invoke(this, ex);
                        await Task.Delay(1000); // Wait before retrying
                    }
                }
            }, _cancellationTokenSource.Token);
        }

        public void StopListening()
        {
            _isListening = false;
        }

        public void Dispose()
        {
            _isListening = false;
            _cancellationTokenSource?.Cancel();
            _udpClient?.Close();
            _udpClient?.Dispose();
            _cancellationTokenSource?.Dispose();
        }
    }
}
