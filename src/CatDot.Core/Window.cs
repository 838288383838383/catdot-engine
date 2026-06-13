namespace CatDot.Core
{
    public struct WindowProps
    {
        public string Title;
        public int Width;
        public int Height;
        public bool Fullscreen;
        public bool VSync;

        public WindowProps(string title = "CatDot", int width = 1280, int height = 720, bool fullscreen = false, bool vsync = true)
        {
            Title = title;
            Width = width;
            Height = height;
            Fullscreen = fullscreen;
            VSync = vsync;
        }
    }

    public class Window : System.IDisposable
    {
        private WindowProps _props;
        private bool _shouldClose;

        public int Width => _props.Width;
        public int Height => _props.Height;
        public float AspectRatio => (float)_props.Width / _props.Height;
        public bool ShouldClose => _shouldClose;

        public System.Action<int, int> OnResize { get; set; }
        public System.Action<int, int> OnFramebufferSize { get; set; }

        public Window(WindowProps props)
        {
            _props = props;
        }

        public bool Initialize()
        {
            return true;
        }

        public void SetTitle(string title)
        {
            _props.Title = title;
        }

        public void Resize(int width, int height)
        {
            _props.Width = width;
            _props.Height = height;
            if (OnResize != null) OnResize(width, height);
        }

        public void SetShouldClose(bool close)
        {
            _shouldClose = close;
        }

        public void Dispose()
        {
        }
    }
}
