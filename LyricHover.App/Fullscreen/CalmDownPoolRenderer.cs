using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LyricHover.App.Fullscreen
{
    internal sealed class CalmDownPoolRenderer : FrameworkElement, IFullscreenSongEffectRenderer
    {
        public const string EffectId = "taylor-swift-calm-down-pool";
        public const string EffectType = "calm-down-pool";
        private const double DesignWidth = 1100;
        private const double DesignHeight = 600;
        private const double RainbowLeg = 21;

        private static readonly Brush Water = Gradient("#8CE8CF", "#38B9AD");
        private static readonly Brush FlamingoPink = Gradient("#FFD2D9", "#E44782");
        private static readonly Brush LetterFace = Gradient("#FFE39D", "#FF785C");
        private static readonly Brush LetterSide = Solid("#AD3043");
        private static readonly Brush Dark = Solid("#382639");
        private static readonly Brush Cream = Solid("#FFF0C4");
        private static readonly Brush PinkLight = Solid("#FFC1CE");
        private static readonly Brush PinkStripe = Solid("#FD789B");
        private static readonly Brush FloatingShadow = Solid("#49176C5B");
        private static readonly Brush LyricsShade = MakeLyricsShade();
        private static readonly Pen PinkOutline = Stroke("#A94269", 1.8);
        private static readonly Pen FlamingoShine = Stroke("#B9FFE9ED", 2.2);
        private static readonly Pen LetterEdge = Stroke("#FFE2A5", 2.6);
        private static readonly Pen Wave = Stroke("#79EFFFEA", 1.5);
        private static readonly Geometry Flamingo = Shape(
            "M 19,-9.94 C 23,-12 29,-20 27,-27 C 25,-36 24,-44 33,-51 C 42,-57 55,-54 61,-47 L 54,-37 " +
            "C 48,-42 42,-43 39,-39 C 35,-35 39,-27 40,-20 C 42,-12 42,-5 39,-1.20 A 46,23 0 1 1 19,-9.94 Z " +
            "M -27,10 A 26,9 0 1 0 25,10 A 26,9 0 1 0 -27,10 Z");
        private static readonly Geometry Beak = Shape("M 54,-47 C 61,-50 67,-46 69,-41 L 65,-35 C 61,-37 57,-39 52,-39 Z");
        private static readonly Geometry BeakTip = Shape("M 65,-44 C 70,-43 72,-39 69,-34 L 66,-32 L 64,-36 L 66,-40 Z");
        private static readonly Geometry Shine = Shape("M -39,7 C -32,0 -21,-3 -12,-3 M 32,-47 C 39,-53 48,-51 51,-49");
        private static readonly Brush[] Rainbow = {
            Solid("#A991EC"), Solid("#6DD4F2"), Solid("#A5E793"), Solid("#FFE273"), Solid("#FFAB73"), Solid("#F77796")
        };
        private static readonly double[] RainbowEdges = { .105, .24, .42, .61, .80, 1 };
        private static readonly Geometry[][] Arches = BuildArches();
        private static readonly Geometry[] PoolRing = BuildPoolRing();
        private static readonly Geometry Oh = MakeOh();
        private readonly Canvas layer;
        private readonly Stopwatch ambient = new Stopwatch();
        private SongEffectRenderContext context;
        private CalmDownCues cues;
        private TimeSpan? lastFrame;
        private double lastMediaTime = double.NaN;

        public CalmDownPoolRenderer(Canvas layer)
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
            var changedLyrics = context == null || !ReferenceEquals(context.Lyrics, nextContext.Lyrics) ||
                context.TrackDuration != nextContext.TrackDuration;
            var repaint = changedLyrics || context.Bounds != nextContext.Bounds ||
                context.LyricsSafeArea != nextContext.LyricsSafeArea ||
                context.Quality != nextContext.Quality || context.ReduceMotion != nextContext.ReduceMotion;
            if (changedLyrics) cues = new CalmDownCues(nextContext.Lyrics, nextContext.TrackDuration);
            context = nextContext;
            var visible = context.IsVisible && !context.Bounds.IsEmpty && context.Bounds.Width > 0 && context.Bounds.Height > 0;
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            SetRendering(visible && !StaticMode);
            if (!visible) return;
            Width = context.Bounds.Width;
            Height = context.Bounds.Height;
            Canvas.SetLeft(this, context.Bounds.X);
            Canvas.SetTop(this, context.Bounds.Y);
            var position = MediaSeconds();
            if (repaint || position != lastMediaTime) InvalidateVisual();
            lastMediaTime = position;
        }

        public void Deactivate()
        {
            IsActive = false;
            SetRendering(false);
            ambient.Reset();
            Visibility = Visibility.Collapsed;
            context = null;
            cues = null;
            lastMediaTime = double.NaN;
        }

        public void Dispose()
        {
            Deactivate();
            layer.Children.Remove(this);
        }

        private double MediaSeconds() => (context.MediaPosition?.Invoke() ?? TimeSpan.Zero).TotalSeconds;

        private void SetRendering(bool enabled)
        {
            if (IsRendering == enabled) return;
            IsRendering = enabled;
            lastFrame = null;
            if (enabled)
            {
                ambient.Start();
                CompositionTarget.Rendering += OnFrame;
            }
            else
            {
                ambient.Stop();
                CompositionTarget.Rendering -= OnFrame;
            }
        }

        private void OnFrame(object sender, EventArgs args)
        {
            if (!(args is RenderingEventArgs frame)) return;
            var interval = context.Quality == FullscreenRenderQuality.Balanced30Fps ? 32 : 15;
            if (lastFrame.HasValue && (frame.RenderingTime - lastFrame.Value).TotalMilliseconds < interval) return;
            lastFrame = frame.RenderingTime;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (!IsActive || RenderSize.Width <= 0 || RenderSize.Height <= 0) return;
            var time = StaticMode ? 0 : ambient.Elapsed.TotalSeconds;
            var position = MediaSeconds();
            var chorus = cues.At(position);
            dc.PushTransform(new ScaleTransform(RenderSize.Width / DesignWidth, RenderSize.Height / DesignHeight));
            dc.DrawRectangle(Water, null, new Rect(0, 0, DesignWidth, DesignHeight));
            DrawPool(dc, time);
            if (chorus != null)
            {
                DrawRainbows(dc, chorus, position);
                if (cues.IsFinal(chorus) && !StaticMode) DrawFinalSweep(dc, position - chorus.Settle - 2.34);
            }
            DrawFlamingo(dc, 111 + 12 * Math.Sin(time * .9), 477 + 9 * Math.Cos(time * 1.1), 1.35, 1);
            DrawFlamingo(dc, 1014 + 13 * Math.Cos(time * .75), 110 + 8 * Math.Sin(time * .95), .90, -1);
            dc.Pop();

            var lyrics = context.LyricsSafeArea;
            if (!lyrics.IsEmpty)
            {
                lyrics.Offset(-context.Bounds.X, -context.Bounds.Y);
                lyrics.Inflate(RenderSize.Width * .15, RenderSize.Height * .25);
                dc.DrawRectangle(LyricsShade, null, lyrics);
            }
            dc.PushOpacity(.55);
            dc.DrawRectangle(LyricsShade, null, new Rect(-RenderSize.Width * .15, RenderSize.Height * .43,
                RenderSize.Width * .76, RenderSize.Height * .70));
            dc.Pop();
            if (chorus != null)
            {
                dc.PushTransform(new ScaleTransform(RenderSize.Width / DesignWidth, RenderSize.Height / DesignHeight));
                DrawLetters(dc, chorus, position);
                dc.Pop();
            }
        }

        private void DrawPool(DrawingContext dc, double time)
        {
            var waves = new StreamGeometry();
            using (var line = waves.Open())
            {
                for (var row = 0; row < 19; row++)
                {
                    var y = 31 * row + 13;
                    line.BeginFigure(new Point(0, y + 9 * Math.Sin(time + row)), false, false);
                    for (var x = 24; x <= DesignWidth + 24; x += 24)
                        line.LineTo(new Point(x, y + 9 * Math.Sin(x * .012 + time + row)), true, true);
                }
            }
            dc.DrawGeometry(null, Wave, waves);
            dc.PushTransform(new RotateTransform(-9, 0, 33));
            for (var x = -40; x < DesignWidth + 180; x += 66)
            {
                dc.DrawRectangle(Cream, null, new Rect(x, 8, 33, 32));
                dc.DrawRectangle(Rainbow[4], null, new Rect(x + 33, 8, 33, 32));
            }
            dc.Pop();
            dc.PushTransform(new TranslateTransform(65 + 16 * Math.Sin(time * 1.13), 164 + 12 * Math.Cos(time * 1.2)));
            dc.PushTransform(new RotateTransform(-15 + 6 * Math.Sin(time * 1.7)));
            for (var i = 0; i < PoolRing.Length; i++)
                dc.DrawGeometry(i % 2 == 0 ? PinkLight : PinkStripe, null, PoolRing[i]);
            dc.Pop();
            dc.Pop();
            dc.PushTransform(new RotateTransform(16 + 4 * Math.Sin(time), 174, 550));
            dc.DrawRoundedRectangle(Rainbow[4], PinkOutline, new Rect(113 + 12 * Math.Sin(time), 466, 104, 213), 29, 29);
            dc.DrawRoundedRectangle(Cream, null, new Rect(139 + 12 * Math.Sin(time), 485, 9, 160), 5, 5);
            dc.Pop();
            dc.DrawEllipse(FloatingShadow, null, new Point(1033, 503), 73, 70);
            dc.DrawEllipse(Rainbow[3], null, new Point(1029, 493 + 7 * Math.Cos(time)), 72, 72);
            dc.DrawEllipse(null, FlamingoShine, new Point(1029, 493 + 7 * Math.Cos(time)), 57, 57);
            for (var ray = 0; ray < 8; ray++)
            {
                var angle = ray * Math.PI / 4 + time * .12;
                var center = new Point(1029, 493 + 7 * Math.Cos(time));
                dc.DrawLine(FlamingoShine, center, center + new Vector(57 * Math.Cos(angle), 57 * Math.Sin(angle)));
            }
        }

        private void DrawRainbows(DrawingContext dc, CalmDownCues.Chorus chorus, double position)
        {
            var opacity = 1 - Ease((position - chorus.Settle - .12) / 1.64);
            if (opacity <= 0) return;
            for (var i = CalmDownCues.BeatCount - 1; i >= 0; i--)
            {
                var age = position - chorus.Beats[i];
                if (age < 0) continue;
                var entry = StaticMode ? 1 : PopIn(age);
                var overshoot = StaticMode ? 0 : .085 * Math.Sin(Math.PI * Ease(age / .37));
                var scale = .67 + .33 * entry + overshoot;
                dc.PushOpacity(opacity * entry);
                dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, DesignWidth / 2, DesignHeight * (1 + (1 - entry) * .12)));
                for (var band = 0; band < Rainbow.Length; band++)
                    dc.DrawGeometry(Rainbow[band], null, Arches[i][band]);
                dc.Pop();
                dc.Pop();
            }
        }

        private static void DrawFinalSweep(DrawingContext dc, double age)
        {
            if (age <= 0 || age >= 2.8) return;
            var opacity = Ease(age / .6) * (1 - Ease((age - 1.6) / 1.2));
            dc.PushOpacity(opacity * .68);
            dc.PushTransform(new TranslateTransform(DesignWidth * .5, DesignHeight * (.34 + .33 * Ease(age / 2.8))));
            dc.PushTransform(new RotateTransform(-14));
            for (var band = 0; band < Rainbow.Length; band++)
                dc.DrawRectangle(Rainbow[Rainbow.Length - 1 - band], null,
                    new Rect(-DesignWidth, (band - 3) * 23, 2 * DesignWidth, 23.3));
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }

        private static void DrawFlamingo(DrawingContext dc, double x, double y, double scale, double direction)
        {
            dc.PushTransform(new MatrixTransform(direction * scale, 0, 0, scale, x, y));
            dc.DrawEllipse(FloatingShadow, null, new Point(4, 31), 49, 11);
            dc.DrawGeometry(FlamingoPink, PinkOutline, Flamingo);
            dc.DrawGeometry(Cream, null, Beak);
            dc.DrawGeometry(Dark, null, BeakTip);
            dc.DrawEllipse(Dark, null, new Point(48, -47), 1.65, 1.65);
            dc.DrawGeometry(null, FlamingoShine, Shine);
            dc.Pop();
        }

        private void DrawLetters(DrawingContext dc, CalmDownCues.Chorus chorus, double position)
        {
            var recede = Ease((position - chorus.Settle) / 1.53);
            if (recede >= 1) return;
            for (var i = 0; i < CalmDownCues.BeatCount; i++)
            {
                var age = position - chorus.Beats[i];
                if (age < 0) break;
                var entry = StaticMode ? 1 : PopIn(age);
                var bounce = StaticMode ? 0 : Math.Sin(Math.PI * Ease(age / .37));
                var scale = (.49 + .042 * i) * (.61 + .39 * entry + .10 * bounce);
                var shift = StaticMode ? 0 : recede;
                var y = DesignHeight * (.86 - .142 * i + .08 * (1 - entry) - .033 * bounce + .065 * shift);
                DrawOh(dc, DesignWidth * (.068 - .003 * i - .030 * shift), y, scale, -1, entry * (1 - recede));
                DrawOh(dc, DesignWidth * (.932 + .003 * i + .030 * shift), y, scale, 1, entry * (1 - recede));
            }
        }

        private static void DrawOh(DrawingContext dc, double x, double y, double scale, int side, double opacity)
        {
            dc.PushOpacity(opacity);
            dc.PushTransform(new TranslateTransform(x, y));
            dc.PushTransform(new RotateTransform(side * 15));
            dc.PushTransform(new MatrixTransform(scale, 0, side * .12 * scale, scale, 0, 0));
            for (var slice = 9; slice > 0; slice--)
            {
                dc.PushTransform(new TranslateTransform(side * 1.65 * slice, 1.35 * slice));
                dc.DrawGeometry(LetterSide, null, Oh);
                dc.Pop();
            }
            dc.DrawGeometry(LetterFace, LetterEdge, Oh);
            dc.Pop();
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }

        private static Geometry[][] BuildArches()
        {
            var result = new Geometry[CalmDownCues.BeatCount][];
            for (var arch = 0; arch < result.Length; arch++)
            {
                result[arch] = new Geometry[Rainbow.Length];
                var step = (RainbowEdges[arch + 1] - RainbowEdges[arch]) / Rainbow.Length;
                for (var band = 0; band < Rainbow.Length; band++)
                {
                    var start = RainbowEdges[arch] + band * step - (arch > 0 || band > 0 ? .0009 : 0);
                    var end = RainbowEdges[arch] + (band + 1) * step;
                    result[arch][band] = MakeBand(start, end);
                }
            }
            return result;
        }

        private static Geometry[] BuildPoolRing()
        {
            var sectors = new Geometry[8];
            for (var i = 0; i < sectors.Length; i++)
            {
                var start = i * Math.PI / 4;
                var end = start + Math.PI / 4 + .002;
                var sector = new StreamGeometry();
                using (var path = sector.Open())
                {
                    path.BeginFigure(new Point(98 * Math.Cos(start), 98 * Math.Sin(start)), true, true);
                    path.ArcTo(new Point(98 * Math.Cos(end), 98 * Math.Sin(end)), new Size(98, 98), 0, false, SweepDirection.Clockwise, true, true);
                    path.LineTo(new Point(56 * Math.Cos(end), 56 * Math.Sin(end)), true, true);
                    path.ArcTo(new Point(56 * Math.Cos(start), 56 * Math.Sin(start)), new Size(56, 56), 0, false, SweepDirection.Counterclockwise, true, true);
                }
                sector.Freeze();
                sectors[i] = sector;
            }
            return sectors;
        }

        private static Geometry MakeBand(double inner, double outer)
        {
            var innerRadius = new Size(DesignWidth * .5 * inner, (DesignHeight - RainbowLeg) * inner);
            var outerRadius = new Size(DesignWidth * .5 * outer, (DesignHeight - RainbowLeg) * outer);
            var band = new StreamGeometry();
            using (var path = band.Open())
            {
                path.BeginFigure(new Point(-outerRadius.Width, 0), true, true);
                path.LineTo(new Point(-outerRadius.Width, -RainbowLeg), true, true);
                path.ArcTo(new Point(outerRadius.Width, -RainbowLeg), outerRadius, 0, false, SweepDirection.Clockwise, true, true);
                path.LineTo(new Point(outerRadius.Width, 0), true, true);
                path.LineTo(new Point(innerRadius.Width, 0), true, true);
                path.LineTo(new Point(innerRadius.Width, -RainbowLeg), true, true);
                path.ArcTo(new Point(-innerRadius.Width, -RainbowLeg), innerRadius, 0, false, SweepDirection.Counterclockwise, true, true);
                path.LineTo(new Point(-innerRadius.Width, 0), true, true);
            }
            band.Freeze();
            return band;
        }

        private static Geometry MakeOh()
        {
            var text = new FormattedText("OH", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Impact, Arial Black, Segoe UI"), FontStyles.Normal,
                    FontWeights.Normal, FontStretches.Normal), 116, Brushes.White, 1);
            var geometry = text.BuildGeometry(new Point(0, 0)).Clone();
            var bounds = geometry.Bounds;
            geometry.Transform = new TranslateTransform(-bounds.X - bounds.Width / 2, -bounds.Y - bounds.Height / 2);
            geometry.Freeze();
            return geometry;
        }

        private static double Ease(double value)
        {
            var t = Math.Clamp(value, 0, 1);
            return t * t * (3 - 2 * t);
        }

        private static double PopIn(double age)
        {
            var remaining = 1 - Math.Clamp(age / .19, 0, 1);
            return 1 - remaining * remaining * remaining;
        }

        private static Geometry Shape(string data)
        {
            var geometry = Geometry.Parse(data);
            geometry.Freeze();
            return geometry;
        }

        private static Color ColorOf(string value) => (Color)ColorConverter.ConvertFromString(value);

        private static Brush Solid(string value)
        {
            var brush = new SolidColorBrush(ColorOf(value));
            brush.Freeze();
            return brush;
        }

        private static Brush Gradient(string start, string end)
        {
            var brush = new LinearGradientBrush(ColorOf(start), ColorOf(end), 85);
            brush.Freeze();
            return brush;
        }

        private static Pen Stroke(string value, double thickness)
        {
            var pen = new Pen(Solid(value), thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            return pen;
        }

        private static Brush MakeLyricsShade()
        {
            var brush = new RadialGradientBrush(ColorOf("#B91B3934"), ColorOf("#001B3934"))
            {
                RadiusX = .50, RadiusY = .50, Center = new Point(.50, .50), GradientOrigin = new Point(.50, .50)
            };
            brush.GradientStops.Insert(1, new GradientStop(ColorOf("#9D1B3934"), .55));
            brush.Freeze();
            return brush;
        }
    }
}
