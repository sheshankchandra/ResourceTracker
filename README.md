# Resource Tracker

A Windows system monitoring console app that tracks CPU, RAM, and disk usage with plugin support.

## Quick Start

**Prerequisites**: .NET 9.0 SDK + Windows OS

```bash
dotnet restore
dotnet build
dotnet run
```

## ⚠️ Important: Fix Log File Path First!

**Before running, you MUST update the log file path in `appsettings.json`:**

```json
"FileLoggingPluginSettings": {
  "LogFilePath": "C:/Users/YOUR_USERNAME/AppData/Local/SystemMonitor/Logs/system-monitor.log"
}
```

Replace `YOUR_USERNAME` with your actual Windows username, or use a different path you have write access to. The current path `C:/Users/shesh/...` won't work on your machine!

## What It Does

- Monitors system resources every 3 seconds
- Logs data to a file (if path is correct)
- Sends data to an API endpoint
- Shows real-time stats in console

## Project Structure

```
ResourceTracker/
├── Core/           # Interfaces & data models
├── Infrastructure/ # Windows system monitoring
├── Plugins/        # API integration & file logging
└── Program.cs      # Main entry point
```

## Configuration

Edit `appsettings.json` to customize:
- **MonitoringIntervalSeconds**: How often to collect data (default: 3)
- **ApiSettings**: API endpoint for data integration
- **FileLoggingPluginSettings**: **CHANGE THE LOG FILE PATH!**

## Common Issues & Fixes

### ❌ "Log file path is not configured"
**Fix**: Update `LogFilePath` in `appsettings.json` to a path you can write to.

### ❌ "Error creating log directory"
**Fix**: Use a simpler path like `C:/temp/monitor.log` or ensure the directory exists.

### ❌ Visual Studio won't load config
**Fix**: 
1. Check that `Properties/launchSettings.json` exists
2. Verify appsettings files are set to copy to output in `.csproj`
3. Try running from command line first: `dotnet run`

### ❌ Permission errors
**Fix**: Run as administrator or use a path in your user directory.

## Running from Visual Studio

1. Open `ResourceTracker.sln`
2. Set as startup project
3. Press F5

**Pro tip**: If it fails in VS, try `dotnet run` from command line first to test your config.

## Architecture

Clean separation with plugins:
- **Core**: Interfaces & models
- **Infrastructure**: Windows monitoring
- **Plugins**: File logging + API integration

Easy to add new plugins without touching core code.
