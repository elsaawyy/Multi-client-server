using System;
using System.IO;
using System.IO.Compression;

namespace CompressionServer
{
    /// <summary>
    /// Provides GZip compression functionality.
    /// </summary>
    public static class CompressionService
    {
        /// <summary>
        /// Compresses a byte array using GZipStream and returns the compressed bytes.
        /// </summary>
        /// <param name="data">The raw file bytes to compress.</param>
        /// <returns>Compressed byte array.</returns>
        public static byte[] Compress(byte[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Data cannot be null or empty.", nameof(data));

            using (var outputStream = new MemoryStream())
            {
                // GZipStream writes compressed data into the MemoryStream
                using (var gzip = new GZipStream(outputStream, CompressionMode.Compress, leaveOpen: true))
                {
                    gzip.Write(data, 0, data.Length);
                    // GZipStream must be flushed/closed before reading outputStream
                }

                return outputStream.ToArray();
            }
        }

        /// <summary>
        /// Calculates and returns a human-readable compression ratio string.
        /// </summary>
        public static string GetCompressionRatio(long originalSize, long compressedSize)
        {
            if (originalSize == 0) return "N/A";
            double ratio = (1.0 - (double)compressedSize / originalSize) * 100.0;
            return $"{ratio:F1}%";
        }
    }
}
