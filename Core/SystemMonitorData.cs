namespace SystemMonitor.Core
{
    public class SystemMonitorData
    {
        public double CpuUsage { get; set; }
        public double RamUsedMb { get; set; }
        public double RamTotalMb { get; set; }
        public double DiskUsedMb { get; set; }
        public double DiskTotalMb { get; set; }
    }
}