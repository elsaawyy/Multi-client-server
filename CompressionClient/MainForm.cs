using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CompressionClient
{
    /// <summary>
    /// Main GUI window for the GZip Compression Client.
    /// Allows the user to select a file, send it to the server,
    /// receive the compressed result, and save it locally.
    /// </summary>
    public class MainForm : Form
    {
        // ── Controls ─────────────────────────────────────────────────────────
        private TextBox txtFilePath = null!;
        private Button btnBrowse = null!;
        private TextBox txtHost = null!;
        private TextBox txtPort = null!;
        private Button btnSend = null!;
        private ProgressBar progressBar = null!;
        private Label lblStatus = null!;
        private Label lblOriginalSize = null!;
        private Label lblCompressedSize = null!;
        private Label lblRatio = null!;
        private RichTextBox rtbLog = null!;
        private Panel panelTop = null!;
        private Panel panelStats = null!;

        public MainForm()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Builds all UI controls programmatically — no designer file needed.
        /// </summary>
        private void InitializeComponent()
        {
            // ── Form settings ─────────────────────────────────────────────
            this.Text = "GZip File Compression Client";
            this.Size = new Size(640, 580);
            this.MinimumSize = new Size(560, 540);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(240, 242, 245);
            this.Font = new Font("Segoe UI", 9.5f);

            // ── Top panel (file selection + server settings) ───────────────
            panelTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 200,
                Padding = new Padding(16),
                BackColor = Color.White
            };

            // Title label
            var lblTitle = new Label
            {
                Text = "🗜  GZip File Compression Client",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(33, 37, 41),
                AutoSize = true,
                Location = new Point(16, 12)
            };

            // File path label + textbox + browse button
            var lblFile = MakeLabel("File to compress:", new Point(16, 52));

            txtFilePath = new TextBox
            {
                Location = new Point(16, 70),
                Width = 480,
                Height = 28,
                Font = this.Font,
                PlaceholderText = "Select a file..."
            };

            btnBrowse = MakeButton("Browse…", new Point(504, 68), 100);
            btnBrowse.Click += BtnBrowse_Click;

            // Host + Port
            var lblHost = MakeLabel("Server Host:", new Point(16, 112));
            txtHost = new TextBox
            {
                Location = new Point(16, 130),
                Width = 180,
                Text = "127.0.0.1",
                Font = this.Font
            };

            var lblPort = MakeLabel("Port:", new Point(210, 112));
            txtPort = new TextBox
            {
                Location = new Point(210, 130),
                Width = 80,
                Text = "5000",
                Font = this.Font
            };

            // Send button
            btnSend = MakeButton("⬆  Send & Compress", new Point(16, 162), 200);
            btnSend.BackColor = Color.FromArgb(13, 110, 253);
            btnSend.ForeColor = Color.White;
            btnSend.FlatStyle = FlatStyle.Flat;
            btnSend.FlatAppearance.BorderSize = 0;
            btnSend.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnSend.Click += BtnSend_Click;

            panelTop.Controls.AddRange(new Control[]
            {
                lblTitle, lblFile, txtFilePath, btnBrowse,
                lblHost, txtHost, lblPort, txtPort, btnSend
            });

            // ── Stats panel ───────────────────────────────────────────────
            panelStats = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                Padding = new Padding(16, 8, 16, 8),
                BackColor = Color.FromArgb(248, 249, 250)
            };

            lblOriginalSize   = MakeStatLabel("Original:  —", new Point(16, 12));
            lblCompressedSize = MakeStatLabel("Compressed:  —", new Point(180, 12));
            lblRatio          = MakeStatLabel("Saved:  —", new Point(360, 12));

            lblStatus = new Label
            {
                Text = "Ready.",
                ForeColor = Color.FromArgb(80, 80, 80),
                AutoSize = false,
                Width = 580,
                Location = new Point(16, 40),
                Font = new Font("Segoe UI", 9f)
            };

            panelStats.Controls.AddRange(new Control[]
            {
                lblOriginalSize, lblCompressedSize, lblRatio, lblStatus
            });

            // ── Progress bar ──────────────────────────────────────────────
            progressBar = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 18,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Style = ProgressBarStyle.Continuous
            };

            // ── Log panel ─────────────────────────────────────────────────
            var lblLog = new Label
            {
                Text = "Activity Log",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(90, 90, 90),
                Dock = DockStyle.Top,
                Height = 24,
                Padding = new Padding(8, 4, 0, 0)
            };

            rtbLog = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.FromArgb(200, 230, 200),
                Font = new Font("Consolas", 9f),
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };

            // Add controls in reverse dock order (Fill needs to be last)
            this.Controls.Add(rtbLog);
            this.Controls.Add(lblLog);
            this.Controls.Add(progressBar);
            this.Controls.Add(panelStats);
            this.Controls.Add(panelTop);
        }

        // ── Event handlers ───────────────────────────────────────────────────

        private void BtnBrowse_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Select a file to compress",
                Filter = "All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                txtFilePath.Text = dialog.FileName;
                var info = new FileInfo(dialog.FileName);
                SetStatus($"File selected: {info.Name}  ({FormatBytes(info.Length)})");
                UpdateStats(info.Length, null);
            }
        }

        private async void BtnSend_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFilePath.Text) || !File.Exists(txtFilePath.Text))
            {
                MessageBox.Show("Please select a valid file.", "No file selected",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(txtPort.Text, out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Please enter a valid port number (1–65535).", "Invalid port",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Disable UI while transferring
            SetUiEnabled(false);
            progressBar.Value = 0;
            ClearStats();

            string filePath = txtFilePath.Text;
            string host = txtHost.Text.Trim();

            try
            {
                // Read file on background thread (don't block UI)
                byte[] fileBytes = await Task.Run(() => File.ReadAllBytes(filePath));
                LogLine($"Read {FormatBytes(fileBytes.Length)} from disk.");

                // Set up the network client with a progress callback
                var client = new NetworkClient(host, port);
                client.OnProgress = (msg, pct) =>
                {
                    // Always marshal back to UI thread
                    Invoke(() =>
                    {
                        SetStatus(msg);
                        if (pct.HasValue) progressBar.Value = pct.Value;
                        LogLine(msg);
                    });
                };

                // Send + receive (async — UI stays responsive)
                byte[] compressed = await client.SendAndReceiveAsync(fileBytes);

                // Determine save path
                string dir = Path.GetDirectoryName(filePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string name = Path.GetFileNameWithoutExtension(filePath);
                string savePath = Path.Combine(dir, $"compressed_{name}.gz");

                await Task.Run(() => File.WriteAllBytes(savePath, compressed));

                // Update stats
                UpdateStats(fileBytes.Length, compressed.Length);
                SetStatus($"✅ Saved: {Path.GetFileName(savePath)}");
                LogLine($"Saved to: {savePath}");
                progressBar.Value = 100;

                MessageBox.Show(
                    $"Compression complete!\n\n" +
                    $"Original:    {FormatBytes(fileBytes.Length)}\n" +
                    $"Compressed: {FormatBytes(compressed.Length)}\n" +
                    $"Saved:         {GetRatio(fileBytes.Length, compressed.Length)}\n\n" +
                    $"File saved as:\n{savePath}",
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                SetStatus($"❌ Error: {ex.Message}");
                LogLine($"ERROR: {ex.Message}");
                progressBar.Value = 0;
                MessageBox.Show($"An error occurred:\n\n{ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetUiEnabled(true);
            }
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private void SetStatus(string msg) => lblStatus.Text = msg;

        private void SetUiEnabled(bool enabled)
        {
            btnSend.Enabled = enabled;
            btnBrowse.Enabled = enabled;
            txtFilePath.Enabled = enabled;
            txtHost.Enabled = enabled;
            txtPort.Enabled = enabled;
        }

        private void UpdateStats(long original, long? compressed)
        {
            lblOriginalSize.Text = $"Original:  {FormatBytes(original)}";
            if (compressed.HasValue)
            {
                lblCompressedSize.Text = $"Compressed:  {FormatBytes(compressed.Value)}";
                lblRatio.Text = $"Saved:  {GetRatio(original, compressed.Value)}";
            }
            else
            {
                lblCompressedSize.Text = "Compressed:  —";
                lblRatio.Text = "Saved:  —";
            }
        }

        private void ClearStats()
        {
            lblCompressedSize.Text = "Compressed:  —";
            lblRatio.Text = "Saved:  —";
        }

        private void LogLine(string message)
        {
            rtbLog.AppendText($"[{DateTime.Now:HH:mm:ss}]  {message}\n");
            rtbLog.ScrollToCaret();
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            return $"{bytes / (1024.0 * 1024):F2} MB";
        }

        private static string GetRatio(long original, long compressed)
        {
            if (original == 0) return "N/A";
            double pct = (1.0 - (double)compressed / original) * 100.0;
            return $"{pct:F1}%";
        }

        private static Label MakeLabel(string text, Point loc) => new Label
        {
            Text = text,
            Location = loc,
            AutoSize = true,
            ForeColor = Color.FromArgb(60, 60, 60)
        };

        private static Label MakeStatLabel(string text, Point loc) => new Label
        {
            Text = text,
            Location = loc,
            AutoSize = true,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = Color.FromArgb(13, 110, 253)
        };

        private static Button MakeButton(string text, Point loc, int width) => new Button
        {
            Text = text,
            Location = loc,
            Width = width,
            Height = 32
        };
    }
}
