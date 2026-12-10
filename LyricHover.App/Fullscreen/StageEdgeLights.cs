using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace LyricHover.App.Fullscreen
{
    internal sealed class StageEdgeLights : FrameworkElement, IDisposable
    {
        private static readonly LinearGradientBrush EdgeFade = CreateEdgeFade();
        private Color[] colors = { Color.FromRgb(117, 168, 255), Color.FromRgb(220, 145, 255) };
        private double sensitivity = 0.5;
        private StageEdgeAnimation animation;
        private StageEdgeLightTuning tuning = new StageEdgeLightTuning();
        private bool enabled;
        private bool rendering;
        private bool previewing;
        private double previewStart;
        private int previewBeat;
        private double frameInterval;
        private double lastFrame;
        private long lastSample;
        private double lastBeat = double.NegativeInfinity;
        private double bassFloor;
        private double previousBass;
        private double previousTransient;
        private double pulse;
        private double previousPulse;
        private double phase;
        private double remainingTravel;
        private int segmentStep = -1;

        public StageEdgeLights()
        {
            Unloaded += (sender, args) => Clear();
        }

        public bool Enabled => enabled;
        public bool NeedsAudio => enabled && !previewing;

        public void Configure(OverlayPlacementSettings settings)
        {
            var options = settings.FullscreenStageEdgeLightOptions;
            if (animation != options.Animation) Clear();
            animation = options.Animation;
            tuning = options.CurrentTuning;
            sensitivity = options.BeatSensitivity / 100;
            enabled = settings.FullscreenStageEdgeLights && !settings.FullscreenReduceMotion &&
                settings.FullscreenRenderQuality != FullscreenRenderQuality.Static;
            frameInterval = settings.EnablePowerSavingMode ||
                settings.FullscreenRenderQuality == FullscreenRenderQuality.Balanced30Fps
                ? 0.032 : 0.015;
            if (!enabled) Clear();
            else InvalidateVisual();
        }

        public void SetColors(Color[] palette)
        {
            colors = palette;
            InvalidateVisual();
        }

        public void SetPreview(bool value)
        {
            value &= enabled;
            if (previewing == value) return;
            Clear();
            previewing = value;
            if (!previewing) return;
            previewStart = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
            previewBeat = -1;
            StartRendering(previewStart);
        }

        public void SetAudio(AudioEnergySnapshot audio)
        {
            if (!NeedsAudio || !IsLoaded) return;
            var now = Stopwatch.GetTimestamp();
            if (audio == null || !audio.IsAvailable || audio.SampleTimestamp == 0 ||
                (now - audio.SampleTimestamp) / (double)Stopwatch.Frequency > 0.25)
            {
                bassFloor *= 0.8;
                previousBass = previousTransient = 0;
                return;
            }
            if (audio.SampleTimestamp == lastSample) return;
            lastSample = audio.SampleTimestamp;

            var signal = 0.72 * audio.Bass + 0.44 * audio.Loudness;
            var bassOnset = Math.Min(2.3 * (audio.Bass - bassFloor), 5 * (audio.Bass - previousBass));
            var onset = Math.Max(audio.Transient - 0.70 * previousTransient, bassOnset);
            bassFloor += (audio.Bass - bassFloor) * 0.18;
            previousBass = audio.Bass;
            previousTransient = audio.Transient;
            var sampleTime = now / (double)Stopwatch.Frequency;
            if (onset > 0.29 - 0.22 * sensitivity && signal > 0.075 - 0.05 * sensitivity &&
                sampleTime - lastBeat >= 0.26)
            {
                BeginBeat(Math.Min(1, onset * 1.25));
                lastBeat = sampleTime;
                StartRendering(sampleTime);
            }
        }

        private void BeginBeat(double strength)
        {
            previousPulse = Math.Min(pulse, 0.42);
            pulse = Math.Max(0.36, strength);
            switch (animation)
            {
                case StageEdgeAnimation.Orbit:
                    remainingTravel = Math.Min(remainingTravel, 0.04) + 0.16;
                    break;
                case StageEdgeAnimation.Wave:
                    remainingTravel = Math.Min(remainingTravel, 0.02) + 0.65 / tuning.WaveCount;
                    break;
                case StageEdgeAnimation.Segments:
                    segmentStep = (segmentStep + 1) % (int)tuning.SegmentCount;
                    break;
            }
        }

        private void StartRendering(double now)
        {
            if (rendering) return;
            rendering = true;
            lastFrame = now - frameInterval;
            CompositionTarget.Rendering += OnRendering;
        }

        private void OnRendering(object sender, EventArgs args)
        {
            var now = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
            var elapsed = now - lastFrame;
            if (elapsed < frameInterval) return;
            lastFrame = now;

            var decay = animation == StageEdgeAnimation.Pulse || animation == StageEdgeAnimation.Segments
                ? 3000 / tuning.FadeMilliseconds : 7;
            pulse *= Math.Exp(-decay * elapsed);
            previousPulse *= Math.Exp(-decay * elapsed);
            if (previewing)
            {
                var beat = (int)((now - previewStart) / (60.0 / 112));
                if (beat != previewBeat)
                {
                    BeginBeat(0.92);
                    previewBeat = beat;
                }
            }
            var travel = remainingTravel * (1 - Math.Exp(-10 * elapsed));
            remainingTravel -= travel;
            phase = (phase + travel) % 1;
            if (!previewing && pulse < 0.012 && previousPulse < 0.012 && remainingTravel < 0.001)
            {
                pulse = previousPulse = remainingTravel = 0;
                StopRendering();
            }
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext context)
        {
            if (!enabled || !rendering) return;
            var width = RenderSize.Width;
            var height = RenderSize.Height;
            var depth = Math.Min(45, Math.Min(width, height) * 0.18);
            if (depth < 1) return;

            var perimeter = 2 * (width + height);
            DrawEdge(context, width, depth, 0, perimeter, 0, new Point(0, 0));
            DrawEdge(context, height, depth, width, perimeter, 90, new Point(width, 0));
            DrawEdge(context, width, depth, width + height, perimeter, 180, new Point(width, height));
            DrawEdge(context, height, depth, 2 * width + height, perimeter, 270, new Point(0, height));
        }

        private void DrawEdge(DrawingContext context, double length, double depth, double start,
            double perimeter, double angle, Point origin)
        {
            var stops = new GradientStopCollection();
            var samples = animation == StageEdgeAnimation.Segments ? 20 * tuning.SegmentCount : 96;
            var segments = (int)Math.Ceiling(samples * length / perimeter);
            for (var index = 0; index <= segments; index++)
            {
                var offset = index / (double)segments;
                var position = (start + length * offset) / perimeter;
                var (opacity, mix) = EvaluateLight(position);
                var color = SampleColor(colors.Length > 2 ? position : mix);
                color.A = (byte)(0.75 * Math.Clamp(opacity, 0, 0.92) * 255);
                stops.Add(new GradientStop(color, offset));
            }
            var brush = new LinearGradientBrush(stops, new Point(0, 0), new Point(1, 0));
            var edge = new StreamGeometry();
            using (var outline = edge.Open())
            {
                outline.BeginFigure(new Point(0, 0), true, true);
                outline.LineTo(new Point(length, 0), true, false);
                outline.LineTo(new Point(length - depth, depth), true, false);
                outline.LineTo(new Point(depth, depth), true, false);
            }
            var transform = new Matrix();
            transform.Rotate(angle);
            transform.Translate(origin.X, origin.Y);
            context.PushTransform(new MatrixTransform(transform));
            context.PushOpacityMask(EdgeFade);
            context.DrawGeometry(brush, null, edge);
            context.Pop();
            context.Pop();
        }

        private (double Opacity, double Mix) EvaluateLight(double position)
        {
            var colorPosition = 0.5 - 0.5 * Math.Cos(position * 2 * Math.PI);
            const double boost = 0.955;
            switch (animation)
            {
                case StageEdgeAnimation.Pulse:
                    return (pulse * boost, colorPosition);
                case StageEdgeAnimation.Wave:
                    var wave = 0.5 + 0.5 * Math.Cos((position - phase) * tuning.WaveCount * 2 * Math.PI);
                    return (pulse * boost * (0.14 + 0.86 * wave * wave),
                        0.24 * colorPosition + 0.76 * wave);
                case StageEdgeAnimation.Segments:
                    var count = (int)tuning.SegmentCount;
                    var slot = (position % 1) * count;
                    var index = (int)slot;
                    var gap = tuning.SegmentGap / 200;
                    var edgeDistance = Math.Min(slot - index, index + 1 - slot);
                    var profile = Math.Clamp((edgeDistance - gap) / 0.065, 0, 1);
                    var start = segmentStep < 0 ? 0 : segmentStep % count;
                    var distance = (index - start + count) % count;
                    var level = distance < tuning.ActiveSegmentCount ? pulse :
                        distance == count - 1 ? previousPulse * 0.55 : 0;
                    return (level * profile * boost, index % 2);
                default:
                    var first = TravellingLight(position, phase);
                    var second = 0.72 * TravellingLight(position, phase + 0.5);
                    return (pulse * boost * (0.14 + (first + second) * 0.95),
                        (0.14 + second) / (0.28 + first + second));
            }
        }

        private Color SampleColor(double position)
        {
            if (colors.Length == 1) return colors[0];
            var scaled = Math.Clamp(position, 0, 1) * (colors.Length - 1);
            var index = Math.Min((int)scaled, colors.Length - 2);
            var first = colors[index];
            var second = colors[index + 1];
            var mix = scaled - index;
            return Color.FromRgb(Mix(first.R, second.R, mix), Mix(first.G, second.G, mix), Mix(first.B, second.B, mix));
        }

        private static double TravellingLight(double position, double head)
        {
            var distance = head - position;
            distance -= Math.Floor(distance + 0.5);
            var spread = distance >= 0 ? 0.095 : 0.033;
            return Math.Exp(-0.5 * Math.Pow(distance / spread, 2));
        }

        private static byte Mix(byte first, byte second, double amount) =>
            (byte)(first + (second - first) * amount);

        private static LinearGradientBrush CreateEdgeFade()
        {
            var brush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Colors.White, 0),
                new GradientStop(Color.FromArgb(192, 255, 255, 255), 0.055),
                new GradientStop(Color.FromArgb(77, 255, 255, 255), 0.22),
                new GradientStop(Color.FromArgb(23, 255, 255, 255), 0.51),
                new GradientStop(Color.FromArgb(0, 255, 255, 255), 1)
            }, new Point(0, 0), new Point(0, 1));
            brush.Freeze();
            return brush;
        }

        public void Clear()
        {
            StopRendering();
            previewing = false;
            pulse = previousPulse = bassFloor = phase = remainingTravel = 0;
            previousBass = previousTransient = 0;
            segmentStep = -1;
            lastBeat = double.NegativeInfinity;
            InvalidateVisual();
        }

        private void StopRendering()
        {
            if (!rendering) return;
            CompositionTarget.Rendering -= OnRendering;
            rendering = false;
        }

        public void Dispose() => Clear();
    }
}
