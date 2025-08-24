using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SystemMonitor.Core;
using SystemMonitor.Infrastructure;
using SystemMonitor.Plugins;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

Console.WriteLine($"Environment: {builder.Environment.EnvironmentName}");
Console.WriteLine($"Content root: {builder.Environment.ContentRootPath}");
Console.WriteLine($"Application name: {builder.Environment.ApplicationName}");

// Configure services
builder.Services.AddSingleton<ISystemMonitor, WindowsSystemMonitor>();
builder.Services.AddTransient<IMonitorPlugin, ApiIntegrationPlugin>();
builder.Services.AddTransient<IMonitorPlugin, FileLoggingPlugin>();
builder.Services.AddHttpClient();

// Configure settings
builder.Services.Configure<ApiSettings>(builder.Configuration.GetSection("ApiSettings"));
builder.Services.Configure<FileLoggingPluginSettings>(builder.Configuration.GetSection("FileLoggingPluginSettings"));

// Disable default logging providers
builder.Logging.ClearProviders();

using IHost host = builder.Build();

// Get required services
ISystemMonitor systemMonitor = host.Services.GetRequiredService<ISystemMonitor>();
IEnumerable<IMonitorPlugin> plugins = host.Services.GetServices<IMonitorPlugin>();

// Get monitoring interval from configuration
int monitoringIntervalSeconds = builder.Configuration.GetValue<int>("MonitoringIntervalSeconds");
TimeSpan monitoringInterval = TimeSpan.FromSeconds(monitoringIntervalSeconds > 0 ? monitoringIntervalSeconds : 5);

// Debug configuration values
Console.WriteLine("Configuration values:");
Console.WriteLine($"  MonitoringIntervalSeconds: {monitoringIntervalSeconds}");
Console.WriteLine($"  ApiEndpointUrl: {builder.Configuration["ApiSettings:ApiEndpointUrl"]}");
Console.WriteLine($"  LogFilePath: {builder.Configuration["FileLoggingPluginSettings:LogFilePath"]}");

Console.WriteLine("System Monitor Started");
Console.WriteLine($"Monitoring interval: {monitoringIntervalSeconds} seconds");
Console.WriteLine($"Active plugins: {plugins.Count()}");

// Main monitoring loop
while (true)
{
    try
    {
        // Collect system data
        SystemMonitorData data = systemMonitor.GetMonitorData();

        // Display monitoring data in console
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] CPU: {data.CpuUsage:F1}% | RAM: {data.RamUsedMb:F0} MB | Disk: {data.DiskUsedMb:F0} MB");

        // Process data through plugins
        foreach (IMonitorPlugin plugin in plugins)
        {
            await plugin.ProcessMonitorData(data);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error during monitoring: {ex.Message}");
    }

    await Task.Delay(monitoringInterval);
}