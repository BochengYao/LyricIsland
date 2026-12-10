using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LyricHover.App.Fullscreen
{
    internal sealed class LoverCloudRenderer : FrameworkElement, IFullscreenSongEffectRenderer
    {
        public const string EffectId = "taylor-swift-lover-clouds";
        public const string EffectType = "lover-clouds";
        internal static readonly FontFamily LyricFont = new FontFamily(new Uri("pack://application:,,,/LyricHover.App;component/"),
            "./Assets/#Kalam Light, Segoe Print");

        private static readonly Brush Sky = Gradient("#507CA6", "#8298C2", "#B68DAF", "#DEA39D", "#65587B");
        private static readonly Brush Horizon = Glow(Color.FromRgb(255, 199, 167), .50, .72, .65, .49);
        private static readonly Brush Sunlight = Glow(Color.FromRgb(255, 225, 174), .23, .71, .49, .60);
        private static readonly Brush Vignette = Gradient("#24554780", "#10384C74", "#0040355F", "#1138264B", "#3D372A53");
        private static readonly Brush LyricShade = Glow(Color.FromRgb(65, 62, 105), .5, .51, .50, .49);
        private static readonly Brush PlayerShade = Glow(Color.FromRgb(74, 55, 88), .5, .58, .50, .42);
        private static readonly Lazy<BitmapSource> SkyImage = new Lazy<BitmapSource>(() => LoadTexture("lover-sky.png"));
        private static readonly Lazy<BitmapSource> CloudVeil = new Lazy<BitmapSource>(() => LoadTexture("lover-cloud-veil.png"));

        private readonly Canvas layer;
        private readonly Stopwatch cloudClock = new Stopwatch();
        private SongEffectRenderContext context;
        private LoverLyricCues cues;
        private double lastPosition = double.NaN;
        private TimeSpan? lastFrame;

        public LoverCloudRenderer(Canvas layer)
        {
            this.layer = layer;
            IsHitTestVisible = false;
            ClipToBounds = true;
            Visibility = Visibility.Collapsed;
            layer.Children.Add(this);
        }

        public bool IsActive { get; private set; }
        public bool IsRendering { get; private set; }
        public int VisualCount => IsActive && Visibility == Visibility.Visible ? 1 : 0;
        private bool StaticMode => context.ReduceMotion || context.Quality == FullscreenRenderQuality.Static;

        public void Activate(SongEffectDescriptor descriptor, SongEffectRenderContext nextContext)
        {
            IsActive = true;
            UpdateContext(nextContext);
        }

        public void UpdateContext(SongEffectRenderContext nextContext)
        {
            if (!IsActive) return;
            var rebuildCues = context == null || !ReferenceEquals(context.Lyrics, nextContext.Lyrics) ||
                context.TrackDuration != nextContext.TrackDuration;
            var repaint = rebuildCues || context.Bounds != nextContext.Bounds ||
                context.LyricsSafeArea != nextContext.LyricsSafeArea ||
                context.LyricsOffset != nextContext.LyricsOffset ||
                context.Quality != nextContext.Quality || context.ReduceMotion != nextContext.ReduceMotion;
            context = nextContext;
            if (rebuildCues) cues = new LoverLyricCues(context.Lyrics, context.TrackDuration.TotalSeconds);

            var visible = context.IsVisible && !context.Bounds.IsEmpty && context.Bounds.Width > 0 && context.Bounds.Height > 0;
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            SetRendering(visible && !StaticMode);
            if (!visible) return;

            Width = context.Bounds.Width;
            Height = context.Bounds.Height;
            Canvas.SetLeft(this, context.Bounds.X);
            Canvas.SetTop(this, context.Bounds.Y);
            InvalidateFrame(repaint);
        }

        public void Deactivate()
        {
            IsActive = false;
            SetRendering(false);
            cloudClock.Reset();
            Visibility = Visibility.Collapsed;
            context = null;
            cues = null;
            lastPosition = double.NaN;
        }

        public void Dispose()
        {
            Deactivate();
            layer.Children.Remove(this);
        }

        private void SetRendering(bool enabled)
        {
            if (IsRendering == enabled) return;
            IsRendering = enabled;
            lastFrame = null;
            if (enabled)
            {
                cloudClock.Start();
                CompositionTarget.Rendering += OnRendering;
            }
            else
            {
                cloudClock.Stop();
                CompositionTarget.Rendering -= OnRendering;
            }
        }

        private void OnRendering(object sender, EventArgs args)
        {
            if (!(args is RenderingEventArgs frame)) return;
            var interval = context.Quality == FullscreenRenderQuality.Balanced30Fps ? 32 : 15;
            if (lastFrame.HasValue && (frame.RenderingTime - lastFrame.Value).TotalMilliseconds < interval) return;
            lastFrame = frame.RenderingTime;
            InvalidateFrame(true);
        }

        private void InvalidateFrame(bool repaint)
        {
            var position = StaticMode ? 0 : (context.MediaPosition?.Invoke() ?? TimeSpan.Zero).TotalSeconds;
            if (!repaint && Math.Abs(position - lastPosition) < .001) return;
            lastPosition = position;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (!IsActive || context.Bounds.IsEmpty) return;
            var bounds = new Rect(RenderSize);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            var t = Math.Max(0, lastPosition);
            var cue = StaticMode ? default : cues.At(t + context.LyricsOffset.TotalSeconds);
            var driftTime = StaticMode ? 0 : cloudClock.Elapsed.TotalSeconds;
            var w = bounds.Width;
            var h = bounds.Height;
            var far = .14 * Math.Sin(driftTime / 11 - .7);
            var nearLeft = .21 * Math.Sin(driftTime / 7 - .6);
            var nearRight = .19 * Math.Sin(driftTime / 8.5 + .25);
            var lift = .038 * Math.Sin(driftTime / 5.7);
            var arrival = 1 - LoverLyricCues.Smooth(t / 11);
            var opening = cue.Opening;

            if (SkyImage.Value != null) DrawSky(dc, SkyImage.Value, bounds, driftTime, opening);
            else
            {
                dc.DrawRectangle(Sky, null, bounds);
                dc.DrawRectangle(Horizon, null, bounds);
            }
            DrawCloud(dc, w, h, -.28 + far - .10 * opening - .10 * arrival, .17 + lift * .4, .81, .28, .40);
            DrawCloud(dc, w, h, .46 - far + .18 * opening + .07 * arrival, .08 - lift * .6, .74, .27, .34, true);

            if (cue.Glow > 0)
            {
                dc.PushOpacity(cue.Glow * .84);
                dc.DrawRectangle(Sunlight, null, bounds);
                dc.Pop();
            }

            DrawCloud(dc, w, h, -.39 + nearLeft - .20 * opening - .15 * arrival, .46 + lift, 1.03, .49, .54);
            DrawCloud(dc, w, h, .52 - nearRight + .22 * opening + .12 * arrival, .55 - lift, .91, .44, .53, true);
            DrawCloud(dc, w, h, -.09 - far, .81 + lift, 1.22, .37, .29, true);
            dc.DrawRectangle(Vignette, null, bounds);

            var lyrics = context.LyricsSafeArea;
            if (!lyrics.IsEmpty)
            {
                lyrics.Offset(-context.Bounds.X, -context.Bounds.Y);
                lyrics.Inflate(w * .13, h * .23);
                dc.PushOpacity(.51);
                dc.DrawRectangle(LyricShade, null, lyrics);
                dc.Pop();
            }
            dc.PushOpacity(.48);
            dc.DrawRectangle(PlayerShade, null, new Rect(-w * .15, -h * .10, w * .74, h * 1.45));
            dc.Pop();
        }

        private static BitmapSource LoadTexture(string name)
        {
            using (var stream = SongEffectCatalog.OpenEmbeddedResource("Assets.SongEffects." + name))
            {
                if (stream == null) return null;
                var image = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                image.Freeze();
                return image;
            }
        }

        private static void DrawSky(DrawingContext dc, BitmapSource image, Rect bounds, double position, double opening)
        {
            var scale = Math.Max(bounds.Width / image.PixelWidth, bounds.Height / image.PixelHeight);
            scale *= 1.09 + .20 * opening;
            var width = image.PixelWidth * scale;
            var height = image.PixelHeight * scale;
            var x = (bounds.Width - width) * .50 + bounds.Width * .033 * Math.Sin(position / 34);
            var y = (bounds.Height - height) * .52 + bounds.Height * .018 * Math.Sin(position / 29);
            dc.DrawImage(image, new Rect(x, y, width, height));
        }

        private static void DrawCloud(DrawingContext dc, double width, double height,
            double x, double y, double w, double h, double opacity, bool flip = false)
        {
            var cloud = CloudVeil.Value;
            if (cloud == null) return;
            var rect = new Rect(x * width, y * height, w * width, h * height);
            dc.PushOpacity(opacity);
            if (flip) dc.PushTransform(new ScaleTransform(-1, 1, rect.X + rect.Width / 2, 0));
            dc.DrawImage(cloud, rect);
            if (flip) dc.Pop();
            dc.Pop();
        }

        private static Brush Gradient(params string[] colors)
        {
            var brush = new LinearGradientBrush { StartPoint = new Point(.32, 0), EndPoint = new Point(.62, 1) };
            for (var i = 0; i < colors.Length; i++)
                brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(colors[i]), i / (double)(colors.Length - 1)));
            brush.Freeze();
            return brush;
        }

        private static Brush Glow(Color color, double x, double y, double radiusX, double radiusY)
        {
            var brush = new RadialGradientBrush
            {
                Center = new Point(x, y), GradientOrigin = new Point(x, y), RadiusX = radiusX, RadiusY = radiusY
            };
            brush.GradientStops.Add(new GradientStop(color, 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(120, color.R, color.G, color.B), .48));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
            brush.Freeze();
            return brush;
        }

    }
}
