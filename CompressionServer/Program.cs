using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CompressionServer
{
    /// <summary>
    /// Entry point for the multi-threaded GZip Compression Server.
    /// Listens on TCP port 5000 and spawns a Task per connected client.
    /// </summary>
    class Program
    {
        private const int Port = 5000;
        private static int _clientCounter = 0;

        static async Task Main(string[] args)
        {
            Console.Title = "GZip Compression Server";
            Console.WriteLine("╔══════════════════════════════════════════╗");
            Console.WriteLine("║     GZip File Compression Server         ║");
            Console.WriteLine("╚══════════════════════════════════════════╝");
            Console.WriteLine();

            var listener = new TcpListener(IPAddress.Any, Port);

            try
            {
                listener.Start();
                Log($"Server started. Listening on port {Port}...");
                Log("Waiting for clients. Press Ctrl+C to stop.\n");

                // Accept clients in an infinite loop — each client handled on its own Task
                while (true)
                {
                    // AcceptTcpClientAsync does NOT block other clients
                    TcpClient client = await listener.AcceptTcpClientAsync();

                    // Assign a unique ID to this client for logging
                    int clientId = Interlocked.Increment(ref _clientCounter);

                    // Spin up an independent Task — server is immediately free to accept next client
                    var handler = new ClientHandler(client, clientId);
                    Task.Run(() => handler.Handle());
                }
            }
            catch (Exception ex)
            {
                Log($"Fatal server error: {ex.Message}");
            }
            finally
            {
                listener.Stop();
                Log("Server stopped.");
            }
        }

        private static void Log(string message)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [SERVER] {message}");
        }
    }
}
