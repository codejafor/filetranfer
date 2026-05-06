# FileCmdWriter — Setup & Usage Guide

## What This App Does
FileCmdWriter is a simple Windows desktop application.
- You type content into a text area.
- Click **Write Files** and the app saves that content as `filecmds.lst` into:
  - `C:\DLX\filecmds.lst`
  - `D:\DLX\filecmds.lst`
- If the folders don't exist yet, the app creates them automatically.
- A status log at the bottom tells you whether each write succeeded or failed.

---

## Requirements
- Windows 10 or 11
- **.NET 6.0 Runtime (Desktop)** — free download from Microsoft:
  https://dotnet.microsoft.com/en-us/download/dotnet/6.0
  → Download the **.NET Desktop Runtime 6.x** (x64 for most PCs)

---

## How to Build & Run

### Option A — Using Visual Studio (Recommended for beginners)
1. Install **Visual Studio Community** (free): https://visualstudio.microsoft.com/
   - During install, select the workload: **".NET Desktop Development"**
2. Open Visual Studio → **File → Open → Project/Solution**
3. Browse to the `FileCmdWriter` folder and open `FileCmdWriter.csproj`
4. Press **F5** (or click the green ▶ Run button) to build and launch the app.

### Option B — Using the .NET CLI (Command Prompt)
1. Install the **.NET 6 SDK**: https://dotnet.microsoft.com/en-us/download/dotnet/6.0
2. Open a Command Prompt and navigate to the project folder:
   ```
   cd path\to\FileCmdWriter
   ```
3. Build and run:
   ```
   dotnet run
   ```
4. To create a standalone `.exe`:
   ```
   dotnet publish -c Release -r win-x64 --self-contained true
   ```
   The `.exe` will appear in `bin\Release\net6.0-windows\win-x64\publish\`

---

## Project Files
| File | Purpose |
|------|---------|
| `Program.cs` | Entry point — starts the application |
| `MainForm.cs` | All UI and file-writing logic |
| `FileCmdWriter.csproj` | Project configuration |

---

## Troubleshooting
| Problem | Solution |
|---------|----------|
| "D drive not found" error in status log | That's expected if you don't have a D: drive. The app will still write to C:\DLX successfully. |
| "Access denied" error | Run the app as Administrator (right-click → Run as administrator) |
| App won't start | Make sure .NET 6 Desktop Runtime is installed |
