using System;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace CompressionClient
{
    /// <summary>
    /// Handles all TCP socket communication with the compression server.
    /// Runs asynchronously so the UI remains responsive during transfer.
    /// </summary>
    public class NetworkClient
    {
        private readonly string _host;
        private readonly int _port;

        // Reports progress: (stage message, optional 0-100 percent)
        public Action<string, int?>? OnProgress { get; set; }

        public NetworkClient(string host, int port)
        {
            _host = host;
            _port = port;
        }

        /// <summary>
        /// Sends <paramref name="fileBytes"/> to the server and returns the
        /// compressed bytes received back.  Fully async — never blocks the UI thread.
        /// </summary>
        public async Task<byte[]> SendAndReceiveAsync(byte[] fileBytes)
        {
            Report("Connecting to server...", 0);

            using var tcpClient = new TcpClient();
            await tcpClient.ConnectAsync(_host, _port);

            Report("Connected. Sending file...", 10);

            using var stream = tcpClient.GetStream();

            // ── SEND 1: File size as 8-byte long ─────────────────────────────
            byte[] sizeBytes = BitConverter.GetBytes((long)fileBytes.Length);
            await stream.WriteAsync(sizeBytes, 0, sizeBytes.Length);

            // ── SEND 2: File bytes in chunks ──────────────────────────────────
            const int chunkSize = 4096;
            int totalSent = 0;

            while (totalSent < fileBytes.Length)
            {
                int toSend = Math.Min(chunkSize, fileBytes.Length - totalSent);
                await stream.WriteAsync(fileBytes, totalSent, toSend);
                totalSent += toSend;

                // Update progress bar (sending = 10% → 50%)
                int pct = 10 + (int)((double)totalSent / fileBytes.Length * 40);
                Report($"Sending file... {totalSent:N0}/{fileBytes.Length:N0} bytes", pct);
            }

            await stream.FlushAsync();
            Report("Waiting for server to compress...", 55);

            // ── RECEIVE 1: Compressed file size (8 bytes) ────────────────────
            byte[] compSizeBuffer = await ReadExactAsync(stream, 8);
            long compressedSize = BitConverter.ToInt64(compSizeBuffer, 0);

            if (compressedSize <= 0)
                throw new Exception($"Server returned invalid compressed size: {compressedSize}");

            Report($"Receiving compressed file ({compressedSize:N0} bytes)...", 60);

            // ── RECEIVE 2: Compressed bytes (loop) ───────────────────────────
            byte[] compressedData = await ReadExactAsync(stream, (int)compressedSize);

            Report("Transfer complete.", 100);
            return compressedData;
        }

        /// <summary>
        /// Reads exactly <paramref name="count"/> bytes from the stream,
        /// looping until all data arrives.
        /// </summary>
        private static async Task<byte[]> ReadExactAsync(NetworkStream stream, int count)
        {
            byte[] buffer = new byte[count];
            int totalRead = 0;

            while (totalRead < count)
            {
                int bytesRead = await stream.ReadAsync(buffer, totalRead, count - totalRead);
                if (bytesRead == 0)
                    throw new Exception("Connection closed before all data was received.");
                totalRead += bytesRead;
            }

            return buffer;
        }

        private void Report(string message, int? percent)
        {
            OnProgress?.Invoke(message, percent);
        }
    }
}
