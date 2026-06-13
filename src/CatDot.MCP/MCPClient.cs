using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace CatDot.MCP
{
    public class MCPContent
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "";

        [JsonPropertyName("text")]
        public string Text { get; set; } = "";
    }

    public class MCPClient
    {
        private readonly ILogger<MCPClient> _logger;
        private readonly HttpClient _httpClient;
        private string _serverUrl;
        private bool _initialized;

        public MCPClient(ILogger<MCPClient> logger, HttpClient httpClient = null)
        {
            _logger = logger;
            _httpClient = httpClient ?? new HttpClient();
        }

        public async Task<bool> Connect(string serverUrl)
        {
            try
            {
                _serverUrl = serverUrl;
                _logger.LogInformation("Connecting to MCP server at {Url}", serverUrl);

                var initParams = new
                {
                    protocolVersion = "2024-11-05",
                    capabilities = new { },
                    clientInfo = new { name = "CatDot MCP Client", version = "0.1.0" }
                };

                var initMessage = new MCPMessage
                {
                    Method = "initialize",
                    ParamsString = JsonSerializer.Serialize(initParams)
                };

                var response = await SendMessage(initMessage);
                if (response != null && response.Result != null)
                {
                    _initialized = true;
                    _logger.LogInformation("Connected to MCP server");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to connect to MCP server");
                return false;
            }
        }

        public async Task<string> CallTool(string toolName, Dictionary<string, string> arguments = null)
        {
            if (!_initialized) throw new InvalidOperationException("Client not initialized");

            var callParams = new
            {
                name = toolName,
                arguments = arguments ?? new Dictionary<string, string>()
            };

            var message = new MCPMessage
            {
                Method = "tools/call",
                ParamsString = JsonSerializer.Serialize(callParams)
            };

            var response = await SendMessage(message);
            if (response != null && response.Result != null)
            {
                return response.Result;
            }

            return response != null && response.Error != null ? response.Error.Message : "No response";
        }

        private async Task<MCPMessage> SendMessage(MCPMessage message)
        {
            try
            {
                var json = JsonSerializer.Serialize(message);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var httpResponse = await _httpClient.PostAsync(_serverUrl, content);
                var responseJson = await httpResponse.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<MCPMessage>(responseJson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send MCP message");
                return null;
            }
        }
    }
}
