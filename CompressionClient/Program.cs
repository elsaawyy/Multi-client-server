using System;
using System.Windows.Forms;

namespace CompressionClient
{
    /// <summary>
    /// Entry point for the GZip Compression Client GUI.
    /// </summary>
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // Enable modern Windows visual styles (rounded controls, etc.)
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // High-DPI support (.NET 6+)
            Application.SetHighDpiMode(HighDpiMode.SystemAware);

            Application.Run(new MainForm());
        }
    }
}
