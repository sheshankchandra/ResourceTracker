using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using SystemMonitor.Core;


namespace SystemMonitor.Infrastructure
{
    public class WindowsSystemMonitor : ISystemMonitor, IDisposable
    {
        // P/Invoke declarations for MEMORYSTATUSEX
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private PerformanceCounter _cpuCounter;
        private PerformanceCounter _diskReadCounter;
        private PerformanceCounter _diskWriteCounter;
        private readonly ILogger<WindowsSystemMonitor> _logger;

        public WindowsSystemMonitor(ILogger<WindowsSystemMonitor> logger)
        {
            _logger = logger;
            InitializePerformanceCounters();
        }

        private void InitializePerformanceCounters()
        {
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");

                // Initialize disk counters for a specific drive, e.g., C:
                // You might need to enumerate logical disks for a more robust solution
                string driveName = "C:"; // Use the drive name like "C:\\"
                 if (DriveInfo.GetDrives().Any(d => d.IsReady && d.Name == driveName + "\\"))
                {
                     _diskReadCounter = new PerformanceCounter("PhysicalDisk", "Disk Reads/sec", GetPhysicalDiskInstanceName(driveName));
                     _diskWriteCounter = new PerformanceCounter("PhysicalDisk", "Disk Writes/sec", GetPhysicalDiskInstanceName(driveName));
                 }
                else
                {
                    _logger.LogWarning("Drive {driveLetter} not found or not ready. Disk monitoring will be unavailable.", driveName);
                }


                // The first call to NextValue() is often zero, call it once to initialize
                _cpuCounter.NextValue();
                 _diskReadCounter?.NextValue();
                 _diskWriteCounter?.NextValue();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing performance counters.");
                // Set counters to null to indicate they are not available
                _cpuCounter = null;
                _diskReadCounter = null;
                _diskWriteCounter = null;
            }
        }

        public SystemMonitorData GetMonitorData()
        {
            double cpuUsage = 0;
            double availableRamMb = 0;
            double diskReadSpeed = 0;
            double totalRamMb = 0;
            double diskWriteSpeed = 0;
            double diskUsedMb = 0;
            double diskTotalMb = 0;

            try
            {
                if (_cpuCounter != null)
                {
                    cpuUsage = _cpuCounter.NextValue();
                }
                else
                {
                    _logger.LogWarning("CPU performance counter not initialized.");
                }

                // Get total and available RAM using MEMORYSTATUSEX
                totalRamMb = GetTotalPhysicalMemory();
                availableRamMb = GetAvailablePhysicalMemory();

                 // Calculate disk usage for a specific drive (e.g., C:)
                 string driveLetter = "C:";
                 try
                 {
                     DriveInfo drive = new DriveInfo(driveLetter);
                     if (drive.IsReady)
                     {
                         diskTotalMb = drive.TotalSize / (1024.0 * 1024.0);
                         diskUsedMb = (drive.TotalSize - drive.AvailableFreeSpace) / (1024.0 * 1024.0);
                     }
                     else
                     {
                        _logger.LogWarning("Drive {driveLetter} is not ready. Disk usage data not available.", driveLetter);
                     }
                 }
                 catch (Exception ex)
                 {
                    _logger.LogError(ex, "Error getting disk usage for drive {driveLetter}.", driveLetter);
                 }


                if (_diskReadCounter != null)
                {
                    diskReadSpeed = _diskReadCounter.NextValue();
                }
                else
                { 
                    _logger.LogWarning("Disk read performance counter not initialized.");
                }

                 if (_diskWriteCounter != null)
                {
                    diskWriteSpeed = _diskWriteCounter.NextValue();
                 }
                else
                { 
                    Console.WriteLine("Disk write performance counter not initialized.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error collecting performance data.");
            }

            return new SystemMonitorData
            {
                CpuUsage = cpuUsage,
                RamUsedMb = totalRamMb - availableRamMb,
                RamTotalMb = totalRamMb,
                DiskUsedMb = diskUsedMb,
                DiskTotalMb = diskTotalMb
            };
        }

        private string GetPhysicalDiskInstanceName(string driveLetter)
        {
            try
            {
                PerformanceCounterCategory category = new PerformanceCounterCategory("PhysicalDisk");
                string[] instanceNames = category.GetInstanceNames();

                foreach (string instanceName in instanceNames)
                {
                    using (PerformanceCounter diskCounter = new PerformanceCounter("PhysicalDisk", "% Disk Time", instanceName, readOnly: true))
                    {
                        // Some instance names include the drive letter in parentheses, others are just numbers.
                        // We can't directly map drive letter to physical disk instance name reliably across all systems.
                        // A common pattern is "0 C:", "1 D:", etc. Let's try to find a match.
                        if (instanceName.EndsWith($"({driveLetter.TrimEnd(':')})") || instanceName.EndsWith($" {driveLetter.TrimEnd(':')}"))
                        {
                            return instanceName;
                        }
                         // Fallback: if we can't find a specific instance name, try the first one
                        if (instanceNames.Length > 0)
                        {
                             return instanceNames[0];
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting physical disk instance name for drive {driveLetter}.", driveLetter);
            }

            return null; // Indicate that the physical disk instance name could not be determined
        }

        private double GetTotalPhysicalMemory()
        {
            try
            {
                MEMORYSTATUSEX memStatus = new MEMORYSTATUSEX();
                memStatus.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));

                if (GlobalMemoryStatusEx(ref memStatus))
                {
                    // Convert bytes to MB (ullTotalPhys is in bytes)
                    return (double)(memStatus.ullTotalPhys / (1024 * 1024));
                }
                else
                {
                    _logger.LogWarning("GlobalMemoryStatusEx failed. Error code: {ErrorCode}", Marshal.GetLastWin32Error());
                    return 0;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting total physical memory using MEMORYSTATUSEX.");
                return 0; // Return 0 if unable to get total memory
            }
        }

        private double GetAvailablePhysicalMemory()
        {
            try
            {
                MEMORYSTATUSEX memStatus = new MEMORYSTATUSEX();
                memStatus.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));

                if (GlobalMemoryStatusEx(ref memStatus))
                {
                    // Convert bytes to MB (ullAvailPhys is in bytes)
                    return (double)(memStatus.ullAvailPhys / (1024 * 1024));
                }
                else
                {
                    _logger.LogWarning("GlobalMemoryStatusEx failed. Error code: {ErrorCode}", Marshal.GetLastWin32Error());
                    return 0;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available physical memory using MEMORYSTATUSEX.");
                return 0; // Return 0 if unable to get available memory
            }
        }

        public void Dispose()
        {
            _cpuCounter?.Dispose();
            _diskReadCounter?.Dispose();
            _diskWriteCounter?.Dispose();
        }
    }
}