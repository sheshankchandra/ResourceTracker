using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using SystemMonitor.Core;

namespace SystemMonitor.Plugins
{
    public class FileLoggingPlugin : IMonitorPlugin
    {
        private readonly string? _logFilePath;
        private static readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1);

        public FileLoggingPlugin(IOptions<FileLoggingPluginSettings> settings)
        {
            _logFilePath = settings.Value.LogFilePath;

            if (string.IsNullOrEmpty(_logFilePath))
            {
                Console.WriteLine("Warning: Log file path is not configured. File logging plugin will not write data.");
            }
            else
            {
                try
                {
                    var logDirectory = Path.GetDirectoryName(_logFilePath);
                    if (!string.IsNullOrEmpty(logDirectory) && !Directory.Exists(logDirectory))
                    {
                        Directory.CreateDirectory(logDirectory);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error creating log directory for {_logFilePath}: {ex.Message}");
                    _logFilePath = null;
                }
            }
        }

        /// <summary>
        /// Processes the collected system monitoring data by logging it to a file.
        /// </summary>
        /// <param name="data">The system monitoring data.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public async Task ProcessMonitorData(object data)
        {
            if (string.IsNullOrEmpty(_logFilePath) || !Path.IsPathRooted(_logFilePath))
            {
                return;
            }

            if (data is not SystemMonitorData monitorData)
            {
                return;
            }

            string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - CPU: {monitorData.CpuUsage:F2}%, RAM Used: {monitorData.RamUsedMb:F2} MB, Disk Used: {monitorData.DiskUsedMb:F2} MB";

            try
            {
                await _writeLock.WaitAsync();
                try
                {
                    await File.AppendAllTextAsync(_logFilePath, logEntry + Environment.NewLine);
                }
                finally
                {
                    _writeLock.Release();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FileLoggingPlugin: Error writing to log file {_logFilePath}: {ex.Message}");
            }
        }
    }
}