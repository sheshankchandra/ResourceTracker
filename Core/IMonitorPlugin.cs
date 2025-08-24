namespace SystemMonitor.Core
{
    public interface IMonitorPlugin
    {
        /// <summary>
        /// Processes the collected system monitoring data.
        /// </summary>
        /// <param name="data">An object or data structure containing the monitoring data.</param>
        Task ProcessMonitorData(object data);
    }
}