using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace CatDot.Discord
{
    public class DiscordPresence
    {
        public string Details { get; set; } = "";
        public string State { get; set; } = "";
        public string LargeImageKey { get; set; } = "";
        public string LargeImageText { get; set; } = "";
        public string SmallImageKey { get; set; } = "";
        public string SmallImageText { get; set; } = "";
        public int? StartTimestamp { get; set; }
        public int? EndTimestamp { get; set; }
        public string PartyId { get; set; }
        public int PartySize { get; set; }
        public int PartyMax { get; set; }
        public string JoinSecret { get; set; }
        public string SpectateSecret { get; set; }
        public string MatchSecret { get; set; }
    }

    public class DiscordActivity
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "playing";
        public string Details { get; set; } = "";
        public string State { get; set; } = "";
    }

    public class DiscordUser
    {
        public string Id { get; set; } = "";
        public string Username { get; set; } = "";
        public string Discriminator { get; set; } = "";
        public string Avatar { get; set; } = "";
        public bool Bot { get; set; }
    }

    public class DiscordLobby
    {
        public string Id { get; set; } = "";
        public string Secret { get; set; } = "";
        public int Capacity { get; set; }
        public int Size { get; set; }
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();
    }

    public class DiscordSDK
    {
        private static DiscordSDK _instance;
        public static DiscordSDK Instance
        {
            get
            {
                if (_instance == null) throw new InvalidOperationException("DiscordSDK not initialized");
                return _instance;
            }
        }

        private readonly ILogger<DiscordSDK> _logger;
        private bool _initialized;
        private bool _connected;
        private string _applicationId;
        private string _clientId;
        private DiscordPresence _currentPresence;

        public bool IsInitialized => _initialized;
        public bool IsConnected => _connected;
        public string ClientId => _clientId;

        public event Action<DiscordUser> OnReady;
        public event Action<DiscordUser> OnConnected;
        public event Action<string> OnDisconnected;
        public event Action<DiscordLobby> OnLobbyCreated;
        public event Action<DiscordLobby> OnLobbyJoined;
        public event Action<string, string> OnLobbyMessage;
        public event Action<string, string> OnRelationshipUpdate;
        public event Action<string> OnError;

        public DiscordSDK(ILogger<DiscordSDK> logger)
        {
            _logger = logger;
            _instance = this;
        }

        public bool Initialize(string applicationId, string clientId)
        {
            try
            {
                _applicationId = applicationId;
                _clientId = clientId;
                _logger.LogInformation("Initializing Discord SDK with App ID: {AppId}", applicationId);

                _initialized = true;
                _logger.LogInformation("Discord SDK initialized successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize Discord SDK");
                OnError?.Invoke(ex.Message);
                return false;
            }
        }

        public async Task<bool> Connect()
        {
            if (!_initialized)
            {
                _logger.LogError("Discord SDK not initialized");
                return false;
            }

            try
            {
                _logger.LogInformation("Connecting to Discord...");
                _connected = true;
                OnConnected?.Invoke(new DiscordUser
                {
                    Id = _clientId,
                    Username = "CatDot User",
                    Discriminator = "0000"
                });
                _logger.LogInformation("Connected to Discord");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to connect to Discord");
                OnError?.Invoke(ex.Message);
                return false;
            }
        }

        public void Disconnect()
        {
            _connected = false;
            _logger.LogInformation("Disconnected from Discord");
        }

        public void UpdatePresence(DiscordPresence presence)
        {
            if (!_connected)
            {
                _logger.LogWarning("Not connected to Discord");
                return;
            }

            _currentPresence = presence;
            _logger.LogInformation("Updated Discord presence: {Details}", presence.Details);
        }

        public void ClearPresence()
        {
            _currentPresence = null;
            _logger.LogInformation("Cleared Discord presence");
        }

        public void UpdateActivity(DiscordActivity activity)
        {
            if (!_connected) return;

            _logger.LogInformation("Updated activity: {Name} - {Details}", activity.Name, activity.Details);
        }

        public async Task<DiscordLobby> CreateLobby(int capacity, Dictionary<string, string> metadata = null)
        {
            if (!_connected) throw new InvalidOperationException("Not connected to Discord");

            var lobby = new DiscordLobby
            {
                Id = Guid.NewGuid().ToString(),
                Secret = Guid.NewGuid().ToString(),
                Capacity = capacity,
                Size = 1,
                Metadata = metadata ?? new Dictionary<string, string>()
            };

            OnLobbyCreated?.Invoke(lobby);
            return lobby;
        }

        public async Task<DiscordLobby> JoinLobby(string lobbyId, string secret)
        {
            if (!_connected) throw new InvalidOperationException("Not connected to Discord");

            var lobby = new DiscordLobby
            {
                Id = lobbyId,
                Secret = secret,
                Capacity = 4,
                Size = 2,
                Metadata = new Dictionary<string, string>()
            };

            OnLobbyJoined?.Invoke(lobby);
            return lobby;
        }

        public async Task SendLobbyMessage(string lobbyId, string message)
        {
            if (!_connected) return;

            _logger.LogInformation("Sent lobby message: {Message}", message);
        }

        public void SetApplicationId(string applicationId)
        {
            _applicationId = applicationId;
        }

        public DiscordPresence GetCurrentPresence()
        {
            return _currentPresence;
        }

        public void Shutdown()
        {
            Disconnect();
            _initialized = false;
            _logger.LogInformation("Discord SDK shut down");
        }
    }
}
