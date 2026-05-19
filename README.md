# GZip Client-Server File Compression System

A complete two-project C# / .NET 8 solution demonstrating:
- Multi-threaded TCP server with GZip compression
- Windows Forms client GUI with async networking

---

## Folder Structure

```
CompressionSolution/
├── CompressionSolution.sln
│
├── CompressionServer/               ← Console App (Server)
│   ├── CompressionServer.csproj
│   ├── Program.cs                   Entry point, TcpListener loop
│   ├── ClientHandler.cs             Per-client handler (runs on Task.Run)
│   └── CompressionService.cs        GZip compression logic
│
└── CompressionClient/               ← Windows Forms App (Client)
    ├── CompressionClient.csproj
    ├── Program.cs                   Entry point (STAThread)
    ├── MainForm.cs                  Full GUI + event handlers
    └── NetworkClient.cs             Async TCP send/receive logic
```

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)  
- Windows (for Windows Forms client)
- Visual Studio 2022 **or** the `dotnet` CLI

---

## How to Run

### Option A — Visual Studio 2022

1. Open `CompressionSolution.sln`
2. Right-click the solution → **Set Startup Projects** → **Multiple startup projects**
3. Set **CompressionServer** to *Start* and **CompressionClient** to *Start*
4. Press **F5**

### Option B — dotnet CLI (two terminals)

**Terminal 1 — Start the server:**
```bash
cd CompressionServer
dotnet run
```
You should see:
```
[12:00:00] Server started. Listening on port 5000...
[12:00:00] Waiting for clients. Press Ctrl+C to stop.
```

**Terminal 2 — Start the client:**
```bash
cd CompressionClient
dotnet run
```
The Windows Forms window will open.

---

## Using the Client

1. Click **Browse…** and pick any file (text, image, PDF, etc.)
2. Confirm the host is `127.0.0.1` and port is `5000`
3. Click **⬆ Send & Compress**
4. Watch the progress bar and activity log
5. When done, a popup shows compression stats and the `.gz` file is saved next to the original

---

## Protocol (Binary, no text)

```
CLIENT → SERVER
  [8 bytes]  file size (long, BitConverter)
  [N bytes]  raw file bytes

SERVER → CLIENT
  [8 bytes]  compressed size (long, BitConverter)
  [M bytes]  GZip-compressed bytes
```

All reads use a loop until exactly the expected number of bytes is received.

---

## Multi-threading

The server uses `async/await` + `Task.Run()`:

```csharp
// Server — accepts next client immediately
TcpClient client = await listener.AcceptTcpClientAsync();
Task.Run(() => new ClientHandler(client, id).Handle());
```

Each `ClientHandler` runs independently. An `Interlocked` counter tracks active connections.

---

## Testing Multiple Clients Simultaneously

Open multiple PowerShell windows and run the client from each:
```bash
dotnet run --project CompressionClient
```
All clients will be served concurrently. Server logs show separate client IDs.

---

## Key Classes

| Class | Project | Responsibility |
|---|---|---|
| `Program` | Server | `TcpListener` loop, spawns `Task` per client |
| `ClientHandler` | Server | Receive bytes → compress → send back |
| `CompressionService` | Server | `GZipStream` wrapper, ratio calculation |
| `Program` | Client | `Application.Run(new MainForm())` |
| `MainForm` | Client | All UI controls, button events |
| `NetworkClient` | Client | Async `TcpClient` send/receive with progress callbacks |

---

## Expected Console Output (Server)

```
[12:01:14] [SERVER] Server started. Listening on port 5000...
[12:01:20] Client #1 connected. Active clients: 1
[12:01:20] Client #1 | Receiving file size...
[12:01:20] Client #1 | File size reported: 1,245,184 bytes
[12:01:20] Client #1 | Receiving file data...
[12:01:20] Client #1 | File received successfully (1,245,184 bytes).
[12:01:20] Client #1 | Compression started...
[12:01:20] Client #1 | Compression finished. Original: 1,245,184 → Compressed: 412,673 bytes (saved 66.9%)
[12:01:20] Client #1 | Sending compressed file...
[12:01:20] Client #1 | Done. Compressed file sent.
[12:01:20] Client #1 disconnected. Active clients remaining: 0
```
"# Multi-client-server" 
