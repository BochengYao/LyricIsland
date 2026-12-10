using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LyricHover.App.Fullscreen
{
    internal sealed class PokerFaceProjectionRenderer : FrameworkElement, IFullscreenSongEffectRenderer
    {
        public const string EffectId = "lady-gaga-poker-face-chess";
        public const string EffectType = "poker-face-chess";
        private const double W = 1200, H = 675, Bpm = 119.1, BeatOffset = .012;
        private static readonly double[] Starts = { 0, 24.66, 40.35, 56.72, 72.87, 81.04, 96.91,
            113.22, 129.30, 144.76, 161.63, 177.79, 193.90, 210.07, 226.15 };
        private static readonly string[] Modes = { "opening", "rows", "diagonal", "domino", "groups",
            "columns", "wave", "domino", "groups", "retro", "crossflip", "groups", "diagonal", "domino", "closing" };
        private static readonly Brush LyricsScrim = LyricsShade();
        private static readonly Brush Background = Solid("#080608");
        private static readonly Brush Shade = Gradient("#00080608", "#70080608", new Point(0, .5), new Point(1, .5));
        private static readonly BitmapSource Red = MakeTile(false);
        private static readonly BitmapSource Silver = MakeTile(true);
        private static readonly Geometry[] Suits = MakeSuits();
        private static readonly Brush RedSuit = Gradient("#B0FFF0E7", "#9AD07C90", new Point(0, 0), new Point(1, 1));
        private static readonly Brush SilverSuit = Solid("#AE541728");
        private readonly Canvas layer;
        private readonly Stack<Matrix> transforms = new Stack<Matrix>();
        private SongEffectRenderContext context;
        private Matrix matrix = Matrix.Identity;
        private TimeSpan? lastFrame;
        private double lastPosition = double.NaN;
        private double formation = 1;

        public PokerFaceProjectionRenderer(Canvas layer)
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

        public void Activate(SongEffectDescriptor descriptor, SongEffectRenderContext next)
        {
            IsActive = true;
            UpdateContext(next);
        }

        public void UpdateContext(SongEffectRenderContext next)
        {
            if (!IsActive || next == null) return;
            context = next;
            var visible = next.IsVisible && !next.Bounds.IsEmpty && next.Bounds.Width > 0 && next.Bounds.Height > 0;
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            SetRendering(visible && next.IsPlaying && !StaticMode);
            if (!visible) return;
            Width = next.Bounds.Width;
            Height = next.Bounds.Height;
            Canvas.SetLeft(this, next.Bounds.X);
            Canvas.SetTop(this, next.Bounds.Y);
            var position = Seconds();
            if (position != lastPosition || !IsRendering) InvalidateVisual();
            lastPosition = position;
        }

        public void Deactivate()
        {
            SetRendering(false);
            IsActive = false;
            Visibility = Visibility.Collapsed;
            context = null;
            lastPosition = double.NaN;
        }

        public void Dispose()
        {
            Deactivate();
            layer.Children.Remove(this);
        }

        private double Seconds() => Math.Max(0, (context?.MediaPosition?.Invoke() ?? TimeSpan.Zero).TotalSeconds);

        private void SetRendering(bool enabled)
        {
            if (IsRendering == enabled) return;
            IsRendering = enabled;
            lastFrame = null;
            if (enabled) CompositionTarget.Rendering += OnFrame;
            else CompositionTarget.Rendering -= OnFrame;
        }

        private void OnFrame(object sender, EventArgs args)
        {
            if (!(args is RenderingEventArgs frame)) return;
            var interval = context.Quality == FullscreenRenderQuality.Balanced30Fps ? 32 : 15;
            if (lastFrame.HasValue && (frame.RenderingTime - lastFrame.Value).TotalMilliseconds < interval) return;
            lastFrame = frame.RenderingTime;
            InvalidateVisual();
        }

        internal static int SceneAt(double seconds)
        {
            for (var i = Starts.Length - 1; i >= 0; i--)
                if (seconds + 1e-7 >= Starts[i]) return i;
            return 0;
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (!IsActive || RenderSize.Width <= 0 || RenderSize.Height <= 0) return;
            var seconds = Seconds();
            var beat = Math.Max(0, (seconds - BeatOffset) * Bpm / 60);
            var pulse = StaticMode ? .3 : Math.Exp(-Mod(beat, 1) * 7);
            var scene = SceneAt(seconds);
            var mode = StaticMode ? "opening" : Modes[scene];
            var local = StaticMode ? 16 : Math.Max(0, beat - Math.Floor(Math.Max(0, (Starts[scene] - BeatOffset) * Bpm / 60)));
            var duration = context.TrackDuration.TotalSeconds > 0 ? context.TrackDuration.TotalSeconds : 237;
            var next = scene + 1 < Starts.Length ? Starts[scene + 1] : duration;
            var entry = scene == 0 ? 1 : Section(seconds, Starts[scene], Starts[scene] + .28);
            var exit = mode == "closing" ? 1 : 1 - Section(seconds, next - 1.05, next);
            formation = StaticMode ? 1 : Math.Min(entry, exit);
            matrix = Matrix.Identity;
            transforms.Clear();
            var scale = Math.Max(RenderSize.Width / W, RenderSize.Height / H);
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, (RenderSize.Width - W * scale) / 2, (RenderSize.Height - H * scale) / 2));
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, W, H)));
            dc.DrawRectangle(Background, null, new Rect(0, 0, W, H));
            dc.PushOpacity(StaticMode ? 1 : 1 - Section(seconds, Math.Max(0, duration - 3), duration));
            if ((mode == "domino" || mode == "crossflip") && seconds >= next - .65) local = 7.5;
            switch (mode)
            {
                case "opening": Reveal(dc, local, pulse, false); break;
                case "closing": Reveal(dc, local, pulse, true); break;
                case "rows": Slide(dc, local, pulse, false); break;
                case "columns": Slide(dc, local, pulse, true); break;
                case "diagonal": Diagonal(dc, local, pulse); break;
                case "domino": Flip(dc, local, pulse, false); break;
                case "crossflip": Flip(dc, local, pulse, true); break;
                case "groups": Groups(dc, local, pulse); break;
                case "wave": Wave(dc, local, pulse); break;
                case "retro": Retro(dc, local, pulse); break;
            }
            dc.Pop();
            dc.DrawRectangle(Shade, null, new Rect(490, 0, 710, H));
            dc.Pop();
            dc.Pop();
            if (!context.LyricsSafeArea.IsEmpty)
            {
                var safe = context.LyricsSafeArea;
                safe.Offset(-context.Bounds.X, -context.Bounds.Y);
                safe.Inflate(RenderSize.Width * .08, RenderSize.Height * .14);
                dc.DrawRectangle(LyricsScrim, null, safe);
            }
        }

        private void Tile(DrawingContext dc, double x, double y, double size, double light,
            int suit, double sx = 1, double sy = 1, bool silver = false)
        {
            light = Mix(.95, light, formation);
            if (light < .005 || Math.Abs(sx * sy) < .002) return;
            Push(dc, new TranslateTransform(x, y));
            Push(dc, new ScaleTransform(sx, sy));
            dc.PushOpacity(Math.Min(1, light));
            var halo = size * .14;
            dc.DrawImage(silver ? Silver : Red, new Rect(-size / 2 - halo, -size / 2 - halo, size * 1.28, size * 1.28));
            dc.PushOpacity(formation);
            DrawSuit(dc, Suits[Mod(suit, 4)], silver ? SilverSuit : RedSuit, size);
            dc.Pop();
            if (formation < 1)
            {
                var center = matrix.Transform(new Point(0, 0));
                var row = (int)Math.Round((center.Y - H / 2) / 200);
                var col = (int)Math.Round((center.X - W / 2) / 200);
                dc.PushOpacity(1 - formation);
                Push(dc, new RotateTransform(-Math.Atan2(matrix.M12, matrix.M11) * 180 / Math.PI));
                DrawSuit(dc, Suits[SuitFor(row, col)], RedSuit, size);
                Pop(dc);
                dc.Pop();
            }
            dc.Pop();
            Pop(dc);
            Pop(dc);
        }

        private static void DrawSuit(DrawingContext dc, Geometry suit, Brush brush, double size)
        {
            var bounds = suit.Bounds;
            var scale = size * .48 / Math.Max(bounds.Width, bounds.Height);
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.PushTransform(new TranslateTransform(-bounds.X - bounds.Width / 2, -bounds.Y - bounds.Height / 2));
            dc.DrawGeometry(brush, null, suit);
            dc.Pop();
            dc.Pop();
        }

        private static void Grid(double cell, Action<double, double, int, int> draw, int margin = 2)
        {
            var columns = (int)Math.Ceiling(W / (2 * cell)) + margin;
            var rows = (int)Math.Ceiling(H / (2 * cell)) + margin;
            for (var row = -rows; row <= rows; row++)
                for (var col = -columns; col <= columns; col++)
                    draw(W / 2 + col * cell, H / 2 + row * cell, row, col);
        }

        private void Reveal(DrawingContext dc, double beat, double pulse, bool closing)
        {
            Grid(200, (x, y, row, col) =>
            {
                if (Mod(row + col, 2) != 0) return;
                var distance = Math.Max(Math.Abs(col), Math.Abs(row));
                var light = closing ? 1 - Ease((beat - (5 - distance) * 1.4) / 3) : 1;
                Tile(dc, x, y, 200, light * (.8 + pulse * .22), SuitFor(row, col));
                if (closing) return;
                var wave = Math.Exp(-Mod(beat - distance * .5, 8) * 1.5);
                dc.PushOpacity(wave * .55);
                dc.DrawRectangle(null, new Pen(Solid("#FFAEBB"), 1.25), new Rect(x - 99.3, y - 99.3, 198.6, 198.6));
                dc.Pop();
            });
        }

        private void Slide(DrawingContext dc, double beat, double pulse, bool vertical)
        {
            var block = Math.Floor(beat / 8) * 4;
            var within = Mod(beat, 8);
            var motion = block + Math.Min(4, Step(within));
            var raw = Mod(motion * 200, 400);
            var travel = Mix(Math.Round(raw / 400) * 400, raw, formation);
            Grid(200, (x, y, row, col) =>
            {
                if (Mod(row + col, 2) != 0) return;
                var direction = Mod(vertical ? col : row, 2) != 0 ? 1 : -1;
                Tile(dc, x + (vertical ? 0 : direction * travel), y + (vertical ? direction * travel : 0),
                    200, .87 + pulse * .25, SuitFor(row, col));
            });
        }

        private void Diagonal(DrawingContext dc, double beat, double pulse)
        {
            var angle = (Math.Floor(beat / 16) + Ease(Mod(beat, 16) / 3)) * 45 * formation;
            Push(dc, new RotateTransform(angle, W / 2, H / 2));
            var travel = Mod(beat * 31, 400) * formation;
            Grid(200, (x, y, row, col) =>
            {
                if (Mod(row + col, 2) != 0) return;
                var wave = Mod(beat - (col + row) * .32, 4);
                Tile(dc, x + travel, y - travel, 200, .73 + Math.Exp(-wave * 2) * .34 + pulse * .08, SuitFor(row, col));
            }, 5);
            Pop(dc);
        }

        private void Flip(DrawingContext dc, double beat, double pulse, bool cross)
        {
            var local = Mod(beat, 8);
            Grid(200, (x, y, row, col) =>
            {
                if (Mod(row + col, 2) != 0) return;
                var delay = Clamp(x / W) * 1.1;
                var forward = Ease((local - delay) / 1.1);
                var back = Ease((local - 3.5 - delay) / 1.1);
                var cosine = Math.Cos((forward + back) * Math.PI * formation);
                var scale = Math.Max(.014, Math.Abs(cosine));
                var horizontal = !cross || Mod(row, 2) == 0;
                Tile(dc, x, y, 200, .85 + pulse * .19, SuitFor(row, col),
                    horizontal ? scale : 1, horizontal ? 1 : scale, cosine < 0);
            });
        }

        private void Groups(DrawingContext dc, double beat, double pulse)
        {
            const double size = 400;
            var turn = Math.Floor(beat / 4) + Ease(Mod(beat, 4) / 2);
            var originX = W / 2 - size / 4;
            var originY = H / 2 - size / 4;
            for (var row = (int)Math.Floor(-originY / size); row < Math.Ceiling((H - originY) / size); row++)
                for (var col = (int)Math.Floor(-originX / size); col < Math.Ceiling((W - originX) / size); col++)
                {
                    var direction = Mod(row + col, 2) != 0 ? -1 : 1;
                    dc.PushClip(new RectangleGeometry(new Rect(originX + col * size, originY + row * size, size, size)));
                    Push(dc, new TranslateTransform(originX + (col + .5) * size, originY + (row + .5) * size));
                    var angle = turn * 90 * direction;
                    var aligned = Math.Round(angle / 180) * 180;
                    Push(dc, new RotateTransform(Mix(aligned, angle, formation)));
                    for (var a = -3; a < 3; a++)
                        for (var b = -3; b < 3; b++)
                        {
                            if (Mod(a + b, 2) != 0) continue;
                            Tile(dc, (a + .5) * 200, (b + .5) * 200, 200, .82 + pulse * .23,
                                SuitFor(row * 2 + b + 1, col * 2 + a + 1));
                        }
                    Pop(dc);
                    Pop(dc);
                    dc.Pop();
                }
        }

        private void Wave(DrawingContext dc, double beat, double pulse)
        {
            Grid(200, (x, y, row, col) =>
            {
                if (Mod(row + col, 2) != 0) return;
                var distance = Math.Max(Math.Abs(col), Math.Abs(row));
                var wave = Math.Exp(-Mod(beat - distance * .63, 4) * 1.8);
                Tile(dc, x, y, 200, Mix(.87 + pulse * .25, .66 + wave * .46 + pulse * .05, formation), SuitFor(row, col));
                dc.PushOpacity(wave * .32 * formation);
                dc.DrawRectangle(null, new Pen(Solid("#FF9BA7"), 1), new Rect(x - 99.2, y - 99.2, 198.4, 198.4));
                dc.Pop();
            });
        }

        private void Retro(DrawingContext dc, double beat, double pulse)
        {
            var bar = (int)Math.Floor(beat / 4);
            var inversion = (int)Math.Floor(beat) % 2;
            var cell = Mix(200, 120, formation);
            var silver = bar % 4 == 3 && formation > .5;
            Grid(cell, (x, y, row, col) =>
            {
                var parity = Mod(row + col, 2);
                var opacity = parity == 0 ? Mix(1, inversion == 0 ? 1 : 0, formation) : inversion == 1 ? formation : 0;
                if (opacity <= 0) return;
                dc.PushOpacity(opacity);
                Tile(dc, x, y, cell, .86 + pulse * .2, SuitFor(row, col), 1, 1, silver);
                dc.Pop();
            });
            if (bar % 4 != 3 || formation <= 0) return;
            dc.PushOpacity(formation);
            Push(dc, new TranslateTransform(W / 2, H / 2));
            Push(dc, new RotateTransform(45));
            var size = 93 + Mod(beat, 4) * 36;
            dc.DrawRectangle(Background, null, new Rect(-7 * size, -7 * size, 15 * size, 15 * size));
            for (var row = -7; row <= 7; row++)
                for (var col = -7; col <= 7; col++)
                {
                    if (Mod(row + col + inversion, 2) != 0) continue;
                    Tile(dc, (col + .5) * size, (row + .5) * size, size, .94, SuitFor(row, col), 1, 1, silver);
                }
            Pop(dc);
            Pop(dc);
            dc.Pop();
        }

        private void Push(DrawingContext dc, Transform transform)
        {
            transforms.Push(matrix);
            var next = transform.Value;
            next.Append(matrix);
            matrix = next;
            dc.PushTransform(transform);
        }
        private void Pop(DrawingContext dc) { dc.Pop(); matrix = transforms.Pop(); }
        private static int SuitFor(int row, int col) => Mod((int)Math.Floor(col / 2.0) + row * 2, 4);
        private static int Mod(int value, int period) => (value % period + period) % period;
        private static double Mod(double value, double period) => (value % period + period) % period;
        private static double Clamp(double value) => Math.Min(1, Math.Max(0, value));
        private static double Ease(double value) { var p = Clamp(value); return p * p * (3 - 2 * p); }
        private static double Section(double time, double start, double end) => Ease((time - start) / (end - start));
        private static double Mix(double from, double to, double amount) => from + (to - from) * amount;
        private static double Step(double beat) => Math.Floor(beat) + Ease(Mod(beat, 1));

        private static Brush Solid(string color)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();
            return brush;
        }
        private static Brush Gradient(string start, string end, Point from, Point to)
        {
            var brush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(start),
                (Color)ColorConverter.ConvertFromString(end), from, to);
            brush.Freeze();
            return brush;
        }
        private static Brush LyricsShade()
        {
            var brush = new RadialGradientBrush();
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(105, 8, 6, 8), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 8, 6, 8), 1));
            brush.Freeze();
            return brush;
        }
        private static BitmapSource MakeTile(bool silver)
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                for (var i = 18; i >= 1; i--)
                    dc.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb((byte)(2 + (18 - i) / 3),
                        silver ? (byte)238 : (byte)255, silver ? (byte)223 : (byte)22, silver ? (byte)224 : (byte)56)), i * 2),
                        new Rect(56, 56, 400, 400));
                dc.DrawRectangle(Gradient(silver ? "#EEE7DF" : "#AA142E", silver ? "#928A90" : "#590717",
                    new Point(0, 0), new Point(0, 1)), null, new Rect(56, 56, 400, 400));
                dc.DrawLine(new Pen(Solid(silver ? "#80FFF9ED" : "#59FF7C90"), 1.4), new Point(56.7, 455), new Point(56.7, 56.7));
                dc.DrawLine(new Pen(Solid(silver ? "#80FFF9ED" : "#59FF7C90"), 1.4), new Point(56.7, 56.7), new Point(455, 56.7));
            }
            var image = new RenderTargetBitmap(512, 512, 96, 96, PixelFormats.Pbgra32);
            image.Render(visual);
            image.Freeze();
            return image;
        }
        private static Geometry[] MakeSuits()
        {
            var result = new List<Geometry>();
            foreach (var symbol in new[] { "♠", "♥", "♣", "♦" })
            {
                var text = new FormattedText(symbol, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Georgia"), 174, Brushes.White, 1);
                var geometry = text.BuildGeometry(new Point(0, 0));
                geometry.Freeze();
                result.Add(geometry);
            }
            return result.ToArray();
        }
    }
}
