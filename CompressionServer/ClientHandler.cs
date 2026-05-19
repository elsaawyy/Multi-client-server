using System;
using System.Net.Sockets;
using System.Threading;

namespace CompressionServer
{
    /// <summary>
    /// Handles communication with a single connected client on its own thread.
    /// Each instance is independent — multiple clients run concurrently.
    /// </summary>
    public class ClientHandler
    {
        private readonly TcpClient _client;
        private readonly int _clientId;

        // Thread-safe counter for active connections (shared across all instances)
        private static int _activeClients = 0;

        public ClientHandler(TcpClient client, int clientId)
        {
            _client = client;
            _clientId = clientId;
        }

        /// <summary>
        /// Entry point called by Task.Run() — handles the full client lifecycle.
        /// </summary>
        public void Handle()
        {
            // Increment active client count atomically
            int count = Interlocked.Increment(ref _activeClients);
            Log($"Client #{_clientId} connected. Active clients: {count}");

            try
            {
                using (_client)
                using (var stream = _client.GetStream())
                {
                    // ── STEP 1: Receive file size (8 bytes, as long) ──────────────
                    Log($"Client #{_clientId} | Receiving file size...");
                    byte[] sizeBuffer = ReadExact(stream, 8);
                    long fileSize = BitConverter.ToInt64(sizeBuffer, 0);

                    if (fileSize <= 0)
                    {
                        Log($"Client #{_clientId} | ERROR: Invalid file size ({fileSize}). Closing.");
                        return;
                    }

                    Log($"Client #{_clientId} | File size reported: {fileSize:N0} bytes");

                    // ── STEP 2: Receive file bytes (loop until all received) ──────
                    Log($"Client #{_clientId} | Receiving file data...");
                    byte[] fileData = ReadExact(stream, (int)fileSize);
                    Log($"Client #{_clientId} | File received successfully ({fileData.Length:N0} bytes).");

                    // ── STEP 3: Compress ─────────────────────────────────────────
                    Log($"Client #{_clientId} | Compression started...");
                    byte[] compressed = CompressionService.Compress(fileData);
                    string ratio = CompressionService.GetCompressionRatio(fileSize, compressed.Length);
                    Log($"Client #{_clientId} | Compression finished. " +
                        $"Original: {fileSize:N0} bytes → Compressed: {compressed.Length:N0} bytes " +
                        $"(saved {ratio})");

                    // ── STEP 4: Send compressed file size (8 bytes as long) ──────
                    Log($"Client #{_clientId} | Sending compressed file...");
                    byte[] compressedSizeBytes = BitConverter.GetBytes((long)compressed.Length);
                    stream.Write(compressedSizeBytes, 0, compressedSizeBytes.Length);

                    // ── STEP 5: Send compressed file bytes ───────────────────────
                    stream.Write(compressed, 0, compressed.Length);
                    stream.Flush();

                    Log($"Client #{_clientId} | Done. Compressed file sent.");
                }
            }
            catch (Exception ex)
            {
                Log($"Client #{_clientId} | ERROR: {ex.Message}");
            }
            finally
            {
                int remaining = Interlocked.Decrement(ref _activeClients);
                Log($"Client #{_clientId} disconnected. Active clients remaining: {remaining}");
            }
        }

        /// <summary>
        /// Reads exactly <paramref name="count"/> bytes from the stream.
        /// Loops until all bytes are received — never assumes one Read() gets everything.
        /// </summary>
        private static byte[] ReadExact(NetworkStream stream, int count)
        {
            byte[] buffer = new byte[count];
            int totalRead = 0;

            while (totalRead < count)
            {
                int bytesRead = stream.Read(buffer, totalRead, count - totalRead);
                if (bytesRead == 0)
                    throw new Exception("Connection closed before all data was received.");
                totalRead += bytesRead;
            }

            return buffer;
        }

        private void Log(string message)
        {
            // Prefix with timestamp for easy debugging
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }
}
