using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CatDot.MCP
{
    public class MCPMessage
    {
        [JsonPropertyName("jsonrpc")]
        public string JsonRpc { get; set; } = "2.0";

        [JsonPropertyName("method")]
        public string Method { get; set; } = "";

        [JsonPropertyName("params")]
        public string ParamsString { get; set; }

        [JsonPropertyName("id")]
        public int? Id { get; set; }

        [JsonPropertyName("result")]
        public string Result { get; set; }

        [JsonPropertyName("error")]
        public MCPError Error { get; set; }
    }

    public class MCPError
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = "";
    }

    public class MCPTool
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public Dictionary<string, MCPToolParameter> Parameters { get; set; } = new Dictionary<string, MCPToolParameter>();
        public Func<Dictionary<string, string>, Task<string>> Handler { get; set; }
    }

    public class MCPToolParameter
    {
        public string Type { get; set; } = "string";
        public string Description { get; set; } = "";
        public bool Required { get; set; }
    }

    public class MCPResource
    {
        public string Uri { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string MimeType { get; set; } = "text/plain";
        public Func<Task<string>> ContentProvider { get; set; }
    }

    public class MCPServer
    {
        private readonly Dictionary<string, MCPTool> _tools = new Dictionary<string, MCPTool>();
        private readonly Dictionary<string, MCPResource> _resources = new Dictionary<string, MCPResource>();
        private readonly string _name;
        private readonly string _version;

        public MCPServer(string name = "CatDot MCP Server", string version = "0.1.0")
        {
            _name = name;
            _version = version;
            RegisterDefaultTools();
        }

        private void RegisterDefaultTools()
        {
            RegisterTool(new MCPTool
            {
                Name = "list_tools",
                Description = "List all available tools",
                Handler = async (args) =>
                {
                    var tools = _tools.Values.Select(t => new { name = t.Name, description = t.Description });
                    return JsonSerializer.Serialize(tools);
                }
            });

            RegisterTool(new MCPTool
            {
                Name = "list_resources",
                Description = "List all available resources",
                Handler = async (args) =>
                {
                    var resources = _resources.Values.Select(r => new { uri = r.Uri, name = r.Name, description = r.Description });
                    return JsonSerializer.Serialize(resources);
                }
            });
        }

        public void RegisterTool(MCPTool tool)
        {
            _tools[tool.Name] = tool;
        }

        public void RegisterResource(MCPResource resource)
        {
            _resources[resource.Uri] = resource;
        }

        public async Task<string> HandleMessage(string jsonMessage)
        {
            try
            {
                var message = JsonSerializer.Deserialize<MCPMessage>(jsonMessage);
                if (message == null)
                    return CreateErrorResponse(-32700, "Parse error");

                switch (message.Method)
                {
                    case "initialize":
                        return await HandleInitialize(message);
                    case "tools/list":
                        return await HandleListTools(message);
                    case "tools/call":
                        return await HandleCallTool(message);
                    case "resources/list":
                        return await HandleListResources(message);
                    case "resources/read":
                        return await HandleReadResource(message);
                    default:
                        return CreateErrorResponse(-32601, "Method not found: " + message.Method);
                }
            }
            catch (Exception ex)
            {
                return CreateErrorResponse(-32603, ex.Message);
            }
        }

        private async Task<string> HandleInitialize(MCPMessage message)
        {
            var result = new
            {
                protocolVersion = "2024-11-05",
                capabilities = new { tools = new { listChanged = true }, resources = new { subscribe = true, listChanged = true } },
                serverInfo = new { name = _name, version = _version }
            };
            return CreateResultResponse(message.Id ?? 0, JsonSerializer.Serialize(result));
        }

        private async Task<string> HandleListTools(MCPMessage message)
        {
            var tools = _tools.Values.Select(t => new
            {
                name = t.Name,
                description = t.Description,
                inputSchema = new
                {
                    type = "object",
                    properties = t.Parameters.ToDictionary(
                        p => p.Key,
                        p => new { type = p.Value.Type, description = p.Value.Description }
                    ),
                    required = t.Parameters.Where(p => p.Value.Required).Select(p => p.Key)
                }
            });
            return CreateResultResponse(message.Id ?? 0, JsonSerializer.Serialize(new { tools }));
        }

        private async Task<string> HandleCallTool(MCPMessage message)
        {
            if (string.IsNullOrEmpty(message.ParamsString))
                return CreateErrorResponse(-32602, "Missing params");

            var parameters = JsonSerializer.Deserialize<Dictionary<string, string>>(message.ParamsString);
            string toolName = null;
            if (parameters != null && parameters.ContainsKey("name"))
                toolName = parameters["name"];

            MCPTool tool;
            if (toolName == null || !_tools.TryGetValue(toolName, out tool))
                return CreateErrorResponse(-32601, "Tool not found: " + toolName);

            if (tool.Handler != null)
            {
                var result = await tool.Handler(parameters ?? new Dictionary<string, string>());
                var response = new { content = new[] { new { type = "text", text = result } } };
                return CreateResultResponse(message.Id ?? 0, JsonSerializer.Serialize(response));
            }

            return CreateErrorResponse(-32603, "Tool handler not implemented");
        }

        private async Task<string> HandleListResources(MCPMessage message)
        {
            var resources = _resources.Values.Select(r => new { uri = r.Uri, name = r.Name, description = r.Description, mimeType = r.MimeType });
            return CreateResultResponse(message.Id ?? 0, JsonSerializer.Serialize(new { resources }));
        }

        private async Task<string> HandleReadResource(MCPMessage message)
        {
            if (string.IsNullOrEmpty(message.ParamsString))
                return CreateErrorResponse(-32602, "Missing params");

            var parameters = JsonSerializer.Deserialize<Dictionary<string, string>>(message.ParamsString);
            string uri = null;
            if (parameters != null && parameters.ContainsKey("uri"))
                uri = parameters["uri"];

            if (string.IsNullOrEmpty(uri))
                return CreateErrorResponse(-32602, "Missing uri parameter");

            MCPResource resource;
            if (!_resources.TryGetValue(uri, out resource))
                return CreateErrorResponse(-32601, "Resource not found: " + uri);

            if (resource.ContentProvider == null)
                return CreateErrorResponse(-32603, "Resource content provider not implemented");

            var content = await resource.ContentProvider();
            var response = new { contents = new[] { new { uri, mimeType = resource.MimeType, text = content } } };
            return CreateResultResponse(message.Id ?? 0, JsonSerializer.Serialize(response));
        }

        private string CreateResultResponse(int id, string resultJson)
        {
            var response = new MCPMessage { Id = id, Result = resultJson };
            return JsonSerializer.Serialize(response);
        }

        private string CreateErrorResponse(int code, string msg)
        {
            var response = new MCPMessage { Error = new MCPError { Code = code, Message = msg } };
            return JsonSerializer.Serialize(response);
        }
    }
}
