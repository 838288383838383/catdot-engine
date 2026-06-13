using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace CatDot.Core
{
    public class EngineConfig
    {
        public string AppName { get; set; } = "CatDot";
        public int WindowWidth { get; set; } = 1280;
        public int WindowHeight { get; set; } = 720;
        public bool Fullscreen { get; set; } = false;
        public bool VSync { get; set; } = true;
        public int TargetFPS { get; set; } = 60;
    }

    public class Engine : System.IDisposable
    {
        private static Engine _instance;
        public static Engine Instance
        {
            get
            {
                if (_instance == null) throw new System.InvalidOperationException("Engine not initialized");
                return _instance;
            }
        }

        private readonly ILogger<Engine> _logger;
        private readonly Stopwatch _deltaTimer;
        private readonly Stopwatch _totalTimer;
        private bool _running;

        public float DeltaTime { get; private set; }
        public float TotalTime { get; private set; }
        public bool IsRunning => _running;

        public System.Action<float> UpdateCallback { get; set; }
        public System.Action RenderCallback { get; set; }
        public System.Action OnInit { get; set; }
        public System.Action OnShutdown { get; set; }

        public EngineConfig Config { get; private set; }

        public Engine(ILogger<Engine> logger)
        {
            _logger = logger;
            _deltaTimer = new Stopwatch();
            _totalTimer = new Stopwatch();
            Config = new EngineConfig();
            _instance = this;
        }

        public bool Initialize(EngineConfig config = null)
        {
            Config = config ?? new EngineConfig();

            _logger.LogInformation("Initializing CatDot Engine v{Version}", "0.1.0");
            _logger.LogInformation("Application: {AppName}", Config.AppName);

            if (OnInit != null) OnInit();

            _running = true;
            _totalTimer.Start();
            _deltaTimer.Start();

            _logger.LogInformation("Engine initialized successfully");
            return true;
        }

        public void Run()
        {
            _logger.LogInformation("Starting main loop...");

            while (_running)
            {
                var elapsed = _deltaTimer.Elapsed.TotalSeconds;
                _deltaTimer.Restart();
                DeltaTime = (float)System.Math.Min(elapsed, 0.1);
                TotalTime = (float)_totalTimer.Elapsed.TotalSeconds;

                if (UpdateCallback != null) UpdateCallback(DeltaTime);
                if (RenderCallback != null) RenderCallback();

                if (Config.TargetFPS > 0)
                {
                    var frameTime = _deltaTimer.Elapsed.TotalSeconds;
                    var targetTime = 1.0 / Config.TargetFPS;
                    if (frameTime < targetTime)
                    {
                        System.Threading.Thread.Sleep((int)((targetTime - frameTime) * 1000));
                    }
                }
            }
        }

        public void Quit()
        {
            _logger.LogInformation("Engine shutting down...");
            _running = false;
        }

        public void Dispose()
        {
            if (OnShutdown != null) OnShutdown();
            _totalTimer.Stop();
            _deltaTimer.Stop();
            _logger.LogInformation("Engine disposed");
        }
    }
}
