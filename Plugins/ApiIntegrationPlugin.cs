using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SystemMonitor.Core;

namespace SystemMonitor.Plugins
{
    public class ApiIntegrationPlugin : IMonitorPlugin
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiEndpointUrl;
        private readonly ILogger<ApiIntegrationPlugin> _logger;

        public ApiIntegrationPlugin(HttpClient httpClient, IOptions<ApiSettings> apiSettings, ILogger<ApiIntegrationPlugin> logger)
        {
            _httpClient = httpClient;
            _apiEndpointUrl = apiSettings.Value.ApiEndpointUrl;
            _logger = logger;
            if (string.IsNullOrEmpty(_apiEndpointUrl))
            {
                _logger.LogWarning("API endpoint URL is not configured. API integration plugin will not send data.");
            }
        }

        public async Task ProcessMonitorData(object dataObject)
        {
            if (!(dataObject is SystemMonitorData data))
            {
                _logger.LogError("Invalid data type received by ApiIntegrationPlugin.");
                return;
            }

            if (string.IsNullOrEmpty(_apiEndpointUrl))
            {
                return; // Do not send data if URL is not configured
            }

            try
            {
                var payload = new
                {
                    cpu = data.CpuUsage,
                    ram_used = data.RamUsedMb,
                    disk_used = data.DiskUsedMb
                };

                var jsonPayload = JsonSerializer.Serialize(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await _httpClient.PostAsync(_apiEndpointUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully sent data to API: {StatusCode}", response.StatusCode);
                }
                else
                {
                    _logger.LogError("Error sending data to API: {StatusCode} - {ErrorMessage}", response.StatusCode, await response.Content.ReadAsStringAsync());
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while sending data to API.");
            }
        }
    }
}